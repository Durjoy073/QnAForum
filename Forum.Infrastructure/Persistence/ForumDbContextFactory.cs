using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Forum.Infrastructure.Persistence;

public class ForumDbContextFactory : IDesignTimeDbContextFactory<ForumDbContext>
{
    public ForumDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ForumDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=ForumDb_Dev;Trusted_Connection=True;TrustServerCertificate=True;",
            b => b.MigrationsAssembly("Forum.Infrastructure"));
        return new ForumDbContext(optionsBuilder.Options);
    }
}
