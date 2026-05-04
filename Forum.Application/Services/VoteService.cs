using Forum.Application.Abstractions;
using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Forum.Application.Services;

public class VoteService(IUnitOfWork unitOfWork, IForumUserResolver forumUsers) : IVoteService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IForumUserResolver _forumUsers = forumUsers;

    public async Task<int> GetQuestionScoreAsync(int questionId, CancellationToken cancellationToken = default)
    {
        var votes = await _unitOfWork.Votes
            .Query()
            .Where(v => v.QuestionId == questionId)
            .ToListAsync(cancellationToken);
        return votes.Sum(v => (int)v.VoteType);
    }

    public async Task<int> GetAnswerScoreAsync(int answerId, CancellationToken cancellationToken = default)
    {
        var votes = await _unitOfWork.Votes
            .Query()
            .Where(v => v.AnswerId == answerId)
            .ToListAsync(cancellationToken);
        return votes.Sum(v => (int)v.VoteType);
    }

    public async Task VoteQuestionAsync(int questionId, string userEmail, bool isUpvote, CancellationToken cancellationToken = default)
    {
        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var voteType = isUpvote ? VoteType.Upvote : VoteType.Downvote;

        var existing = await _unitOfWork.Votes
            .Query()
            .FirstOrDefaultAsync(v => v.QuestionId == questionId && v.UserId == user.UserId, cancellationToken);

        if (existing != null)
        {
            if (existing.VoteType == voteType)
                _unitOfWork.Votes.Remove(existing);
            else
            {
                existing.VoteType = voteType;
                _unitOfWork.Votes.Update(existing);
            }
        }
        else
        {
            await _unitOfWork.Votes.AddAsync(new Vote
            {
                QuestionId = questionId,
                UserId = user.UserId,
                VoteType = voteType,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task VoteAnswerAsync(int answerId, string userEmail, bool isUpvote, CancellationToken cancellationToken = default)
    {
        var user = await _forumUsers.GetOrCreateAsync(userEmail, cancellationToken);
        var voteType = isUpvote ? VoteType.Upvote : VoteType.Downvote;

        var existing = await _unitOfWork.Votes
            .Query()
            .FirstOrDefaultAsync(v => v.AnswerId == answerId && v.UserId == user.UserId, cancellationToken);

        if (existing != null)
        {
            if (existing.VoteType == voteType)
                _unitOfWork.Votes.Remove(existing);
            else
            {
                existing.VoteType = voteType;
                _unitOfWork.Votes.Update(existing);
            }
        }
        else
        {
            await _unitOfWork.Votes.AddAsync(new Vote
            {
                AnswerId = answerId,
                UserId = user.UserId,
                VoteType = voteType,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
