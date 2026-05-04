using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class TagRepository(ForumDbContext dbContext)
    : GenericRepository<Tag>(dbContext), ITagRepository
{
}
