using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class RecycleBinTests
{
    private async Task<ApplicationDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        var db = new ApplicationDbContext(options);

        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        db.Users.Add(new ApplicationUser
        {
            Id = "owner",
            UserName = "Owner"
        });

        db.Forums.Add(new Forum
        {
            Id = 1,
            Name = "Test Forum"
        });

        db.DiscussionThreads.Add(new DiscussionThread
        {
            Id = 1,
            Title = "Test Discussion",
            Content = "Test Content",
            ForumId = 1,
            ApplicationUserId = "owner"
        });

        db.Posts.Add(new Post
        {
            Id = 1,
            Title = "Parent",
            Content = "Parent Post",
            DiscussionThreadId = 1,
            ApplicationUserId = "owner"
        });

        db.Posts.Add(new Post
        {
            Id = 2,
            Title = "Reply",
            Content = "Reply Post",
            DiscussionThreadId = 1,
            ParentPostId = 1,
            ApplicationUserId = "owner"
        });

        await db.SaveChangesAsync();

        return db;
    }

    [Theory]
    [InlineData("owner", false, true)]
    [InlineData("other", false, false)]
    [InlineData("other", true, true)]
    public async Task Authorization(
        string userId, bool isAdmin, bool expected)
    {
        var identity = new ClaimsIdentity("Test");

        identity.AddClaim(
            new Claim(ClaimTypes.NameIdentifier, userId));

        if (isAdmin)
        {
            identity.AddClaim(
                new Claim(ClaimTypes.Role, ApplicationRoles.Admin));
        }

        var user = new ClaimsPrincipal(identity);
        var requirement = new IsOwnerOrAdminRequirement();

        var thread = new DiscussionThread
        {
            ApplicationUserId = "owner",
            IsDeleted = true
        };

        var context = new AuthorizationHandlerContext(
            new[] { requirement }, user, thread);

        var handler = new IsOwnerOrAdminHandler();

        await handler.HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
    }

    [Fact]
    public async Task RecycleBin_OnlyShowsOwnedContent()
    {
        await using var db = await CreateDbAsync();

        var service = new DiscussionThreadService(db);

        await service.DeleteAsync(1, "owner");

        Assert.Single(
            await service.GetDeletedThreadsAsync("owner", false));

        Assert.Empty(
            await service.GetDeletedThreadsAsync("other", false));

        Assert.Single(
            await service.GetDeletedThreadsAsync("other", true));
    }

    [Fact]
    public async Task DeletedParent_HidesReplies()
    {
        await using var db = await CreateDbAsync();

        var service = new PostService(db);

        await service.DeleteAsync(1, "owner");

        Assert.Empty(await service.GetForThreadAsync(1));
        Assert.Null(await service.GetAsync(2));

        await service.RestoreAsync(1);

        Assert.Equal(2,
            (await service.GetForThreadAsync(1)).Count);
    }

    [Fact]
    public async Task RestoreDiscussion_KeepsDeletedPostsDeleted()
    {
        await using var db = await CreateDbAsync();

        var threads = new DiscussionThreadService(db);
        var posts = new PostService(db);

        await posts.DeleteAsync(2, "owner");
        await threads.DeleteAsync(1, "owner");

        Assert.Null(await threads.GetAsync(1));
        Assert.Empty(await posts.GetForThreadAsync(1));

        await threads.RestoreAsync(1);

        Assert.NotNull(await threads.GetAsync(1));
        Assert.NotNull(await posts.GetAsync(1));
        Assert.Null(await posts.GetAsync(2));
    }
}
