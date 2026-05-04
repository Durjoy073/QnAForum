using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class QuestionRepository(ForumDbContext dbContext)
    : GenericRepository<Question>(dbContext), IQuestionRepository
{
}
