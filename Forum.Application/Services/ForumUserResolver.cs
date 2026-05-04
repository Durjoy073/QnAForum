using Forum.Application.Abstractions;
using Forum.Domain.Entities;
using Forum.Domain.Repositories;

namespace Forum.Application.Services;

public class ForumUserResolver(IUnitOfWork unitOfWork) : IForumUserResolver
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<User?> FindAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail)) return null;
        var users = await _unitOfWork.Users.FindAsync(u => u.Email == userEmail);
        return users.FirstOrDefault();
    }

    public async Task<User> GetOrCreateAsync(string userEmail, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userEmail))
            throw new ArgumentException("User email is required.", nameof(userEmail));

        var existing = await FindAsync(userEmail, cancellationToken);
        if (existing != null) return existing;

        var user = new User
        {
            Name = userEmail,
            Email = userEmail,
            PasswordHash = string.Empty,
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return user;
    }
}
