using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class CategoryRepository(ForumDbContext dbContext)
    : GenericRepository<Category>(dbContext), ICategoryRepository
{
}
