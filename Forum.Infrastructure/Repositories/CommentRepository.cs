using Forum.Domain.Entities;
using Forum.Domain.Repositories;
using Forum.Infrastructure.Persistence;

namespace Forum.Infrastructure.Repositories;

public class CommentRepository(ForumDbContext dbContext)
    : GenericRepository<Comment>(dbContext), ICommentRepository
{
}
