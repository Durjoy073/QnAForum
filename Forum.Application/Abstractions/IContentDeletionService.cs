namespace Forum.Application.Abstractions;

public interface IContentDeletionService
{
    Task DeleteAnswerWithDependentsAsync(int answerId, CancellationToken cancellationToken = default);
}
