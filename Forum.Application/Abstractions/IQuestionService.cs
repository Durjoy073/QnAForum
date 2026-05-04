using Forum.Application.Dtos;

namespace Forum.Application.Abstractions;

public interface IQuestionService
{
    Task<QuestionDetailsDto?> GetQuestionDetailsAsync(int questionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QuestionListItemDto>> GetLatestQuestionsAsync(int take = 20, CancellationToken cancellationToken = default);
    Task<CreateQuestionDto> GetCreatePageDataAsync(CancellationToken cancellationToken = default);
    Task<QuestionEditDto?> GetForEditAsync(int questionId, string userEmail, CancellationToken cancellationToken = default);
    Task CreateQuestionAsync(string userEmail, string title, string description, int categoryId, IEnumerable<int> tagIds, IEnumerable<string> newTagNames, CancellationToken cancellationToken = default);
    Task UpdateQuestionAsync(string userEmail, int questionId, string title, string description, int categoryId, IEnumerable<int> tagIds, IEnumerable<string> newTagNames, CancellationToken cancellationToken = default);
    Task DeleteQuestionAsync(string userEmail, int questionId, CancellationToken cancellationToken = default);
    Task AcceptAnswerAsync(string userEmail, int questionId, int answerId, CancellationToken cancellationToken = default);
}
