using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Authorization;

internal static class FirstAdminInitializer
{
    internal static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var adminRole = ApplicationRoles.Admin;

        await using var transaction = await db.Database.BeginTransactionAsync();

        var roleExists = await roles.RoleExistsAsync(adminRole);
        if (roleExists && (await users.GetUsersInRoleAsync(adminRole)).Count > 0)
        {
            return;
        }

        var email = configuration["AdminAccount:Email"]?.Trim();
        var password = configuration["AdminAccount:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Set AdminAccount__Email and AdminAccount__Password for first-time setup.");
        }

        if (await users.FindByEmailAsync(email) is not null)
        {
            throw new InvalidOperationException(
                "The email already belongs to an account. Review it before giving administrator access.");
        }

        if (!roleExists)
        {
            EnsureSucceeded(await roles.CreateAsync(new IdentityRole(adminRole)), "create administrator role");
        }

        var administrator = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        EnsureSucceeded(await users.CreateAsync(administrator, password), "create administrator account");
        EnsureSucceeded(await users.AddToRoleAsync(administrator, adminRole), "assign administrator role");

        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var codes = string.Join(", ", result.Errors.Select(error => error.Code));
        throw new InvalidOperationException($"Could not {operation}. Identity errors: {codes}.");
    }
}
