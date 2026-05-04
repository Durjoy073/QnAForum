using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class AnswerRepository(ForumDbContext dbContext)
    : GenericRepository<Answer>(dbContext), IAnswerRepository
{
}
