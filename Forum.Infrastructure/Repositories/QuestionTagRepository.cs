using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class QuestionTagRepository(ForumDbContext dbContext)
    : GenericRepository<QuestionTag>(dbContext), IQuestionTagRepository
{
}
