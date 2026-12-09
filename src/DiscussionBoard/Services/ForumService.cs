using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

public class ForumService
{
    private readonly ApplicationDbContext _context;

    public ForumService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Forum>> GetAllAsync()
    {
        return await _context.Forums
            .Where(f => !f.IsDeleted)
            .ToListAsync();
    }

    public async Task<Forum> CreateAsync(string name, string? description)
    {
        var forumName = name.Trim();
        var forumDescription = description?.Trim() ?? string.Empty;

        if (forumName.Length is 0 or > 100)
        {
            throw new ArgumentException("Enter a forum name between 1 and 100 characters.", nameof(name));
        }

        if (forumDescription.Length > 1000)
        {
            throw new ArgumentException("Keep the description under 1,001 characters.", nameof(description));
        }

        var forum = new Forum
        {
            Name = forumName,
            Description = forumDescription
        };

        _context.Forums.Add(forum);
        await _context.SaveChangesAsync();
        return forum;
    }
}
