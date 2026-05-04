using Forum.Domain.Entities;
using Forum.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Forum.Web.Data;

public static class IdentitySeeder
{
    public static async Task SeedAdminAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var db = scope.ServiceProvider.GetRequiredService<ForumDbContext>();

        const string adminRole = "Admin";
        const string adminEmail = "admin@forum.com";
        const string adminPassword = "Admin@123";

        if (!await roleManager.RoleExistsAsync(adminRole))
            await roleManager.CreateAsync(new IdentityRole(adminRole));

        var user = await userManager.FindByEmailAsync(adminEmail);
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(user, adminRole);
        }
        else if (!await userManager.IsInRoleAsync(user, adminRole))
        {
            await userManager.AddToRoleAsync(user, adminRole);
        }

        const string technologyCategoryName = "Technology";
        if (!await db.Categories.AnyAsync(c => c.Name == technologyCategoryName))
        {
            db.Categories.Add(new Category
            {
                Name = technologyCategoryName,
                Slug = "technology",
                Description = "Questions and discussions about technology.",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        const string technologyTagName = "Tech";
        if (!await db.Tags.AnyAsync(c => c.Name == technologyTagName))
        {
            db.Tags.Add(new Tag
            {
                Name = technologyTagName,
                Slug = "tech",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }
}
