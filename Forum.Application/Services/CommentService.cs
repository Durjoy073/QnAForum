using Forum.Application.Abstractions;
using Forum.Application.Dtos;
using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Forum.Application.Services;

public class CommentService(IUnitOfWork unitOfWork, IForumUserResolver forumUsers) : ICommentService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IForumUserResolver _forumUsers = forumUsers;

    public async Task AddCommentAsync(int answerId, string userEmail, string content, int? parentCommentId = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Content is required.", nameof(content));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);

        if (parentCommentId is { } pid)
        {
            var parent = await _unitOfWork.Comments.GetByIdAsync(pid);
            if (parent == null || parent.AnswerId != answerId)
                throw new InvalidOperationException("Invalid parent comment.");
        }

        var comment = new Comment
        {
            AnswerId = answerId,
            UserId = user.UserId,
            ParentCommentId = parentCommentId,
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Comments.AddAsync(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateCommentAsync(string userEmail, int commentId, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Content is required.", nameof(content));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var comment = await _unitOfWork.Comments.GetByIdAsync(commentId)
            ?? throw new InvalidOperationException("Comment not found.");
        if (comment.UserId != user.UserId)
            throw new UnauthorizedAccessException("You can only edit your own comments.");

        comment.Content = content.Trim();
        comment.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Comments.Update(comment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteCommentAsync(string userEmail, int commentId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var root = await _unitOfWork.Comments.GetByIdAsync(commentId)
            ?? throw new InvalidOperationException("Comment not found.");
        if (root.UserId != user.UserId)
            throw new UnauthorizedAccessException("You can only delete your own comments.");

        var allForAnswer = await _unitOfWork.Comments
            .Query()
            .Where(c => c.AnswerId == root.AnswerId)
            .ToListAsync(cancellationToken);

        var inSubtree = new HashSet<int>();
        void Dfs(int id)
        {
            if (!inSubtree.Add(id)) return;
            foreach (var ch in allForAnswer.Where(c => c.ParentCommentId == id))
                Dfs(ch.CommentId);
        }
        Dfs(commentId);

        var remaining = allForAnswer.Where(c => inSubtree.Contains(c.CommentId)).ToList();
        var remainingIds = remaining.Select(c => c.CommentId).ToHashSet();

        while (remainingIds.Count > 0)
        {
            var leafIds = remainingIds
                .Where(id => !remaining.Any(c => c.ParentCommentId == id && remainingIds.Contains(c.CommentId)))
                .ToList();

            foreach (var id in leafIds)
            {
                var votes = await _unitOfWork.Votes.Query().Where(v => v.CommentId == id).ToListAsync(cancellationToken);
                foreach (var v in votes)
                    _unitOfWork.Votes.Remove(v);

                var entity = remaining.First(c => c.CommentId == id);
                _unitOfWork.Comments.Remove(entity);
                remaining.Remove(entity);
                remainingIds.Remove(id);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CommentTreeDto>> GetCommentsTreeForAnswerAsync(int answerId, CancellationToken cancellationToken = default)
    {
        var comments = await _unitOfWork.Comments
            .Query()
            .Include(c => c.User)
            .Where(c => c.AnswerId == answerId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(cancellationToken);

        var byParent = comments
            .GroupBy(c => c.ParentCommentId ?? -1)
            .ToDictionary(g => g.Key, g => g.ToList());

        return BuildTree(byParent, -1);

        static List<CommentTreeDto> BuildTree(Dictionary<int, List<Comment>> byParent, int parentKey)
        {
            if (!byParent.TryGetValue(parentKey, out var list))
                return new List<CommentTreeDto>();

            return list.Select(c => new CommentTreeDto
            {
                CommentId = c.CommentId,
                AuthorUserId = c.UserId,
                Content = c.Content,
                AuthorName = c.User?.Email ?? "",
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                Replies = BuildTree(byParent, c.CommentId)
            }).ToList();
        }
    }
}
