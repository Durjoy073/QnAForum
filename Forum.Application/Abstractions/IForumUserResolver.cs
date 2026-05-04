using Forum.Domain.Entities;

namespace Forum.Application.Abstractions;

public interface IForumUserResolver
{
    Task<User> GetOrCreateAsync(string userEmail, CancellationToken cancellationToken = default);
    Task<User?> FindAsync(string userEmail, CancellationToken cancellationToken = default);
}
