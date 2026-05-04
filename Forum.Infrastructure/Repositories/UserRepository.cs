using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class UserRepository(ForumDbContext dbContext)
    : GenericRepository<User>(dbContext), IUserRepository
{
}
