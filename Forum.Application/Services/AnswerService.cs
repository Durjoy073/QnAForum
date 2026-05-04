using Forum.Application.Abstractions;
using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Forum.Application.Services;

public class AnswerService(
    IUnitOfWork unitOfWork,
    IForumUserResolver forumUsers,
    IContentDeletionService contentDeletion) : IAnswerService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IForumUserResolver _forumUsers = forumUsers;
    private readonly IContentDeletionService _contentDeletion = contentDeletion;

    public async Task AddAnswerAsync(int questionId, string userEmail, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Content is required.", nameof(content));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var question = await _unitOfWork.Questions.GetByIdAsync(questionId)
            ?? throw new InvalidOperationException("Question not found.");

        var answer = new Answer
        {
            QuestionId = question.QuestionId,
            UserId = user.UserId,
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Answers.AddAsync(answer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAnswerAsync(string userEmail, int answerId, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Content is required.", nameof(content));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var answer = await _unitOfWork.Answers.Query()
            .Include(a => a.Question)
            .FirstOrDefaultAsync(a => a.AnswerId == answerId, cancellationToken)
            ?? throw new InvalidOperationException("Answer not found.");

        if (answer.UserId != user.UserId)
            throw new UnauthorizedAccessException("You can only edit your own answers.");

        answer.Content = content.Trim();
        answer.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Answers.Update(answer);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAnswerAsync(string userEmail, int answerId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));

        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var answer = await _unitOfWork.Answers.Query()
            .Include(a => a.Question)
            .FirstOrDefaultAsync(a => a.AnswerId == answerId, cancellationToken)
            ?? throw new InvalidOperationException("Answer not found.");

        if (answer.UserId != user.UserId)
            throw new UnauthorizedAccessException("You can only delete your own answers.");

        if (answer.Question.AcceptedAnswerId == answer.AnswerId)
        {
            answer.Question.AcceptedAnswerId = null;
            _unitOfWork.Questions.Update(answer.Question);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        await _contentDeletion.DeleteAnswerWithDependentsAsync(answerId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
