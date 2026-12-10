using DiscussionBoard.Data;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

public sealed record ApplicationStatistics(int Users, int Forums, int Discussions, int Posts);

public sealed class ApplicationStatisticsService(ApplicationDbContext context)
{
        public async Task<ApplicationStatistics> GetAsync()
    {
        var users = await context.Users.CountAsync();


        var forums = await context.Forums.CountAsync(f => !f.IsDeleted);

        var discussions = await context.DiscussionThreads.CountAsync(
            t => !t.IsDeleted && !t.Forum.IsDeleted);

        var posts = await context.Database.SqlQuery<int>(
            $"""
            WITH RECURSIVE VisiblePosts(Id, DiscussionThreadId) AS (
                SELECT p.Id, p.DiscussionThreadId
                FROM Posts AS p
                JOIN DiscussionThreads AS t ON t.Id = p.DiscussionThreadId
                JOIN Forums AS f ON f.Id = t.ForumId
                WHERE p.ParentPostId IS NULL
                  AND p.IsDeleted = 0 AND t.IsDeleted = 0 AND f.IsDeleted = 0

                UNION ALL

                SELECT reply.Id, reply.DiscussionThreadId
                FROM Posts AS reply

                JOIN VisiblePosts AS parent ON parent.Id = reply.ParentPostId

                    AND parent.DiscussionThreadId = reply.DiscussionThreadId
                WHERE reply.IsDeleted = 0
            )
            SELECT COUNT(*) AS Value FROM VisiblePosts
            """).ToListAsync();

        return new ApplicationStatistics(users, forums, discussions, posts.Single());
    }
}
