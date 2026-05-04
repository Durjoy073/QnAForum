using Forum.Application.Abstractions;
using Forum.Application.Dtos;
using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Forum.Application.Services;

public class QuestionService(
    IUnitOfWork unitOfWork,
    IVoteService voteService,
    ICommentService commentService,
    IForumUserResolver forumUsers,
    IContentDeletionService contentDeletion) : IQuestionService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IVoteService _voteService = voteService;
    private readonly ICommentService _commentService = commentService;
    private readonly IForumUserResolver _forumUsers = forumUsers;
    private readonly IContentDeletionService _contentDeletion = contentDeletion;

    public async Task<QuestionDetailsDto?> GetQuestionDetailsAsync(int questionId, CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.Questions
            .Query()
            .Include(q => q.Category)
            .Include(q => q.User)
            .Include(q => q.QuestionTags).ThenInclude(qt => qt.Tag)
            .Include(q => q.Answers).ThenInclude(a => a.User);

        var question = await query.FirstOrDefaultAsync(q => q.QuestionId == questionId, cancellationToken);
        if (question == null)
            return null;

        question.ViewCount++;
        _unitOfWork.Questions.Update(question);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var answerList = (question.Answers ?? new List<Answer>()).OrderBy(a => a.CreatedAt).ToList();
        var answerDtos = new List<AnswerDto>();
        foreach (var a in answerList)
        {
            var score = await _voteService.GetAnswerScoreAsync(a.AnswerId, cancellationToken);
            var comments = await _commentService.GetCommentsTreeForAnswerAsync(a.AnswerId, cancellationToken);
            answerDtos.Add(new AnswerDto
            {
                AnswerId = a.AnswerId,
                AuthorUserId = a.UserId,
                Content = a.Content,
                AuthorName = a.User?.Email ?? "",
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt,
                Score = score,
                IsAccepted = question.AcceptedAnswerId == a.AnswerId,
                Comments = comments.ToList()
            });
        }

        var questionScore = await _voteService.GetQuestionScoreAsync(question.QuestionId, cancellationToken);

        return new QuestionDetailsDto
        {
            QuestionId = question.QuestionId,
            AuthorUserId = question.UserId,
            AcceptedAnswerId = question.AcceptedAnswerId,
            Title = question.Title,
            Description = question.Description,
            CategoryName = question.Category?.Name ?? "",
            AuthorName = question.User?.Email ?? "",
            CreatedAt = question.CreatedAt,
            UpdatedAt = question.UpdatedAt,
            ViewCount = question.ViewCount,
            QuestionScore = questionScore,
            TagNames = question.QuestionTags?.Select(qt => qt.Tag.Name).ToList() ?? new List<string>(),
            Answers = answerDtos
        };
    }

    public async Task<IReadOnlyList<QuestionListItemDto>> GetLatestQuestionsAsync(int take = 20, CancellationToken cancellationToken = default)
    {
        var queryable = _unitOfWork.Questions
            .Query()
            .Include(q => q.Category)
            .Include(q => q.Answers)
            .Include(q => q.QuestionTags).ThenInclude(qt => qt.Tag);

        var questions = await queryable
            .OrderByDescending(q => q.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

        return questions.Select(q => new QuestionListItemDto
        {
            QuestionId = q.QuestionId,
            Title = q.Title,
            CategoryId = q.CategoryId,
            CategoryName = q.Category?.Name ?? "",
            TagIds = q.QuestionTags?.Select(qt => qt.TagId).Distinct().ToList() ?? new List<int>(),
            CreatedAt = q.CreatedAt,
            AnswerCount = q.Answers?.Count ?? 0,
            ViewCount = q.ViewCount
        }).ToList();
    }

    public async Task<CreateQuestionDto> GetCreatePageDataAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _unitOfWork.Categories.GetAllAsync();
        var tags = await _unitOfWork.Tags.GetAllAsync();
        return new CreateQuestionDto
        {
            Categories = categories
                .OrderBy(c => c.Name)
                .Select(c => new SelectOptionDto { Value = c.CategoryId.ToString(), Text = c.Name })
                .ToList(),
            Tags = tags
                .OrderBy(t => t.Name)
                .Select(t => new SelectOptionDto { Value = t.TagId.ToString(), Text = t.Name })
                .ToList()
        };
    }

    public async Task<QuestionEditDto?> GetForEditAsync(int questionId, string userEmail, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail)) return null;

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);

        var q = await _unitOfWork.Questions
            .Query()
            .Include(x => x.QuestionTags)
            .FirstOrDefaultAsync(x => x.QuestionId == questionId, cancellationToken);
        if (q == null || q.UserId != user.UserId)
            return null;

        var page = await GetCreatePageDataAsync(cancellationToken);
        return new QuestionEditDto
        {
            QuestionId = q.QuestionId,
            Title = q.Title,
            Description = q.Description,
            CategoryId = q.CategoryId,
            SelectedTagIds = q.QuestionTags.Select(qt => qt.TagId).Distinct().ToList(),
            Categories = page.Categories,
            Tags = page.Tags
        };
    }

    public async Task CreateQuestionAsync(
        string userEmail,
        string title,
        string description,
        int categoryId,
        IEnumerable<int> tagIds,
        IEnumerable<string> newTagNames,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);

        var question = new Question
        {
            Title = title.Trim(),
            Description = description.Trim(),
            CategoryId = categoryId,
            UserId = user.UserId,
            ViewCount = 0,
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Questions.AddAsync(question);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await ReplaceQuestionTagsAsync(question.QuestionId, tagIds, newTagNames, cancellationToken);
    }

    public async Task UpdateQuestionAsync(
        string userEmail,
        int questionId,
        string title,
        string description,
        int categoryId,
        IEnumerable<int> tagIds,
        IEnumerable<string> newTagNames,
        CancellationToken cancellationToken = default)
    {
        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var question = await _unitOfWork.Questions
            .Query()
            .Include(q => q.QuestionTags)
            .FirstOrDefaultAsync(q => q.QuestionId == questionId, cancellationToken)
            ?? throw new InvalidOperationException("Question not found.");

        if (question.UserId != user.UserId)
            throw new UnauthorizedAccessException("You can only edit your own questions.");

        question.Title = title.Trim();
        question.Description = description.Trim();
        question.CategoryId = categoryId;
        question.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Questions.Update(question);

        foreach (var link in question.QuestionTags.ToList())
            _unitOfWork.QuestionTags.Remove(link);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await ReplaceQuestionTagsAsync(question.QuestionId, tagIds, newTagNames, cancellationToken);
    }

    public async Task DeleteQuestionAsync(string userEmail, int questionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var question = await _unitOfWork.Questions.GetByIdAsync(questionId)
            ?? throw new InvalidOperationException("Question not found.");

        if (question.UserId != user.UserId)
            throw new UnauthorizedAccessException("You can only delete your own questions.");

        question.AcceptedAnswerId = null;
        _unitOfWork.Questions.Update(question);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var answerIds = await _unitOfWork.Answers
            .Query()
            .Where(a => a.QuestionId == questionId)
            .Select(a => a.AnswerId)
            .ToListAsync(cancellationToken);

        foreach (var answerId in answerIds)
            await _contentDeletion.DeleteAnswerWithDependentsAsync(answerId, cancellationToken);

        var qVotes = await _unitOfWork.Votes.Query().Where(v => v.QuestionId == questionId).ToListAsync(cancellationToken);
        foreach (var v in qVotes)
            _unitOfWork.Votes.Remove(v);

        var qTags = await _unitOfWork.QuestionTags.Query().Where(qt => qt.QuestionId == questionId).ToListAsync(cancellationToken);
        foreach (var qt in qTags)
            _unitOfWork.QuestionTags.Remove(qt);

        _unitOfWork.Questions.Remove(question);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task AcceptAnswerAsync(string userEmail, int questionId, int answerId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var question = await _unitOfWork.Questions.GetByIdAsync(questionId)
            ?? throw new InvalidOperationException("Question not found.");

        if (question.UserId != user.UserId)
            throw new UnauthorizedAccessException("Only the question author can accept an answer.");

        var answer = await _unitOfWork.Answers.GetByIdAsync(answerId)
            ?? throw new InvalidOperationException("Answer not found.");

        if (answer.QuestionId != question.QuestionId)
            throw new InvalidOperationException("Answer does not belong to this question.");

        question.AcceptedAnswerId = answerId;
        question.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Questions.Update(question);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task ReplaceQuestionTagsAsync(
        int questionId,
        IEnumerable<int> tagIds,
        IEnumerable<string> newTagNames,
        CancellationToken cancellationToken)
    {
        var distinctTagIds = tagIds.Distinct().ToList();
        var cleanedNewNames = newTagNames
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (cleanedNewNames.Count > 0)
        {
            var allTags = await _unitOfWork.Tags.GetAllAsync();
            foreach (var name in cleanedNewNames)
            {
                var existing = allTags.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    distinctTagIds.Add(existing.TagId);
                    continue;
                }

                var slug = ToSlug(name);
                var slugExists = allTags.Any(t => string.Equals(t.Slug, slug, StringComparison.OrdinalIgnoreCase));
                var finalSlug = slugExists ? slug + "-" + DateTime.UtcNow.Ticks : slug;
                var newTag = new Tag
                {
                    Name = name,
                    Slug = finalSlug,
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Tags.AddAsync(newTag);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                allTags = await _unitOfWork.Tags.GetAllAsync();
                distinctTagIds.Add(newTag.TagId);
            }
        }

        distinctTagIds = distinctTagIds.Distinct().ToList();
        foreach (var tagId in distinctTagIds)
        {
            await _unitOfWork.QuestionTags.AddAsync(new QuestionTag
            {
                QuestionId = questionId,
                TagId = tagId
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string ToSlug(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        text = text.Trim().ToLowerInvariant();
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var slug = string.Join("-", parts);
        var allowed = new char[slug.Length];
        var j = 0;
        for (var i = 0; i < slug.Length; i++)
        {
            var c = slug[i];
            if (char.IsLetterOrDigit(c) || c == '-') allowed[j++] = c;
        }

        return new string(allowed, 0, j).Trim('-') switch
        {
            { Length: 0 } => "tag",
            var s => s
        };
    }
}
