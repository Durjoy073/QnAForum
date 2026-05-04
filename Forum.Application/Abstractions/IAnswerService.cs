namespace Forum.Application.Abstractions;

public interface IAnswerService
{
    Task AddAnswerAsync(int questionId, string userEmail, string content, CancellationToken cancellationToken = default);
    Task UpdateAnswerAsync(string userEmail, int answerId, string content, CancellationToken cancellationToken = default);
    Task DeleteAnswerAsync(string userEmail, int answerId, CancellationToken cancellationToken = default);
}
