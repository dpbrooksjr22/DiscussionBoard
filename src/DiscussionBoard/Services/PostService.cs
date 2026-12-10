using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

public class PostService
{
    private readonly ApplicationDbContext _context;

    public PostService(ApplicationDbContext context)
    {
        _context = context;
    }

    /*
    public async Task<List<Post>> GetForThreadAsync(int threadId)
    {
        return await _context.Posts
            .Include(p => p.ApplicationUser)
            .Where(p => p.DiscussionThreadId == threadId && !p.IsDeleted)
            .ToListAsync();
    }
    */

    public async Task<List<Post>> GetForThreadAsync(int threadId)
    {
        var threadExists = await _context.DiscussionThreads
            .AnyAsync(t => t.Id == threadId && !t.IsDeleted);

        if (!threadExists)
            return new List<Post>();

        var posts = await _context.Posts
            .Include(p => p.ApplicationUser)
            .Where(p => p.DiscussionThreadId == threadId && !p.IsDeleted)
            .ToListAsync();

        var visiblePosts = new List<Post>();

        AddVisiblePosts(posts, visiblePosts, null);

        return visiblePosts;
    }

    private void AddVisiblePosts(
        List<Post> posts, List<Post> visiblePosts, int? parentId)
    {
        foreach (var post in posts.Where(p => p.ParentPostId == parentId))
        {
            visiblePosts.Add(post);

            AddVisiblePosts(posts, visiblePosts, post.Id);
        }
    }

    public async Task<Post> AddAsync(Post post)
    {
        _context.Posts.Add(post);
        await _context.SaveChangesAsync();

        return post;
    }

    /*
    public async Task<Post?> GetAsync(int id)
    {
        return await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
    }
    */

    public async Task<Post?> GetAsync(int id)
    {
        var post = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

        if (post == null)
            return null;

        var visiblePosts = await GetForThreadAsync(post.DiscussionThreadId);

        return visiblePosts.FirstOrDefault(p => p.Id == id);
    }

    /*
    public async Task<bool> UpdateAsync(Post post)
    {
        var existingPost = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == post.Id && !p.IsDeleted);

        if (existingPost == null)
            return false;

        existingPost.Title = post.Title;
        existingPost.Content = post.Content;

        await _context.SaveChangesAsync();
        return true;
    }
    */

    public async Task<bool> UpdateAsync(Post post)
    {
        var existingPost = await GetAsync(post.Id);

        if (existingPost == null)
            return false;

        existingPost.Title = post.Title;
        existingPost.Content = post.Content;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var post = await GetAsync(id);

        if (post == null)
        {
            return false;
        }

        post.IsDeleted = true;
        post.DeletedAt = DateTimeOffset.UtcNow;
        post.DeletedByUserId = userId;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<Post?> GetDeletedAsync(int id)
    {
        return await _context.Posts
            .Include(p => p.ApplicationUser)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsDeleted);
    }

    public async Task<bool> RestoreAsync(int id)
    {
        var post = await GetDeletedAsync(id);

        if (post == null)
        {
            return false;
        }

        post.IsDeleted = false;
        post.DeletedAt = null;
        post.DeletedByUserId = null;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<List<Post>> GetDeletedPostsAsync(
        string userId, bool isAdmin)
    {
        return await _context.Posts
            .Include(p => p.ApplicationUser)
            .Where(p => p.IsDeleted &&
                        (isAdmin || p.ApplicationUserId == userId))
            .ToListAsync();
    }
}
