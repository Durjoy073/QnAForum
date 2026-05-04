using Forum.Application.Dtos;

namespace Forum.Application.Abstractions;

public interface ICommentService
{
    Task AddCommentAsync(int answerId, string userEmail, string content, int? parentCommentId = null, CancellationToken cancellationToken = default);
    Task UpdateCommentAsync(string userEmail, int commentId, string content, CancellationToken cancellationToken = default);
    Task DeleteCommentAsync(string userEmail, int commentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CommentTreeDto>> GetCommentsTreeForAnswerAsync(int answerId, CancellationToken cancellationToken = default);
}
