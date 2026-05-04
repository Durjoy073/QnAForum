namespace Forum.Application.Abstractions;

public interface IVoteService
{
    Task<int> GetQuestionScoreAsync(int questionId, CancellationToken cancellationToken = default);
    Task<int> GetAnswerScoreAsync(int answerId, CancellationToken cancellationToken = default);
    Task VoteQuestionAsync(int questionId, string userEmail, bool isUpvote, CancellationToken cancellationToken = default);
    Task VoteAnswerAsync(int answerId, string userEmail, bool isUpvote, CancellationToken cancellationToken = default);
}
