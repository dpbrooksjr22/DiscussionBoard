using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class ApplicationStatisticsServiceTests
{
    private async Task<ApplicationDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        var db = new ApplicationDbContext(options);

        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        return db;
    }

    [Fact]
    public async Task Statistics_StartAtZero()
    {
        await using var db = await CreateDbAsync();

        var service = new ApplicationStatisticsService(db);
        var stats = await service.GetAsync();

        Assert.Equal(0, stats.Users);
        Assert.Equal(0, stats.Forums);
        Assert.Equal(0, stats.Discussions);
        Assert.Equal(0, stats.Posts);
    }

    [Fact]
    public async Task Statistics_UpdateWhenForumAdded()
    {
        await using var db = await CreateDbAsync();

        var service = new ApplicationStatisticsService(db);

        db.Forums.Add(new Forum { Name = "Test Forum" });
        await db.SaveChangesAsync();

        var stats = await service.GetAsync();

        Assert.Equal(1, stats.Forums);
    }
}
