using Forum.Application.Abstractions;
using Forum.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Forum.Application.Services;

public class ContentDeletionService(IUnitOfWork unitOfWork) : IContentDeletionService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task DeleteAnswerWithDependentsAsync(int answerId, CancellationToken cancellationToken = default)
    {
        var comments = await _unitOfWork.Comments
            .Query()
            .Where(c => c.AnswerId == answerId)
            .ToListAsync(cancellationToken);

        var remainingIds = comments.Select(c => c.CommentId).ToHashSet();

        while (remainingIds.Count > 0)
        {
            var leafIds = remainingIds
                .Where(id => !comments.Any(c => c.ParentCommentId == id && remainingIds.Contains(c.CommentId)))
                .ToList();

            foreach (var id in leafIds)
            {
                var commentVotes = await _unitOfWork.Votes
                    .Query()
                    .Where(v => v.CommentId == id)
                    .ToListAsync(cancellationToken);
                foreach (var v in commentVotes)
                    _unitOfWork.Votes.Remove(v);

                var entity = comments.First(c => c.CommentId == id);
                _unitOfWork.Comments.Remove(entity);
                comments.Remove(entity);
                remainingIds.Remove(id);
            }
        }

        var answerVotes = await _unitOfWork.Votes
            .Query()
            .Where(v => v.AnswerId == answerId)
            .ToListAsync(cancellationToken);
        foreach (var v in answerVotes)
            _unitOfWork.Votes.Remove(v);

        var answer = await _unitOfWork.Answers.GetByIdAsync(answerId);
        if (answer != null)
            _unitOfWork.Answers.Remove(answer);
    }
}
