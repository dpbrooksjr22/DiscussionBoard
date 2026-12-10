using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Pages.Discussions;

public class DetailsModel : PageModel
{
    private readonly DiscussionThreadService _threadService;
    private readonly PostService _postService;
    private readonly IApplicationAuthorizationService _authorizationService;

    public DetailsModel(
        DiscussionThreadService threadService,
        PostService postService,
        IApplicationAuthorizationService authorizationService)
    {
        _threadService = threadService;
        _postService = postService;
        _authorizationService = authorizationService;
    }

    public DiscussionThread? Thread { get; set; }

    public List<Post> Posts { get; set; } = new();

    public List<PostTreeBuilder.Node> PostTree { get; set; } = new();

    [BindProperty]
    public ReplyInputModel Input { get; set; } = new();

    public class ReplyInputModel
    {
        [Required]
        [MaxLength(10000)]
        public string Content { get; set; } = string.Empty;

        public int? ParentPostId { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int threadId)
    {
        Thread = await _threadService.GetAsync(threadId);

        if (Thread == null)
        {
            return NotFound();
        }

        Posts = await _postService.GetForThreadAsync(threadId);

        PostTree = PostTreeBuilder.Build(Posts);

        return Page();
    }

    public async Task<IActionResult> OnPostReplyAsync(int threadId)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Challenge();
        }

        var thread = await _threadService.GetAsync(threadId);

        if (thread == null)
        {
            return NotFound();
        }

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (Input.ParentPostId.HasValue)
        {
            var posts = await _postService.GetForThreadAsync(threadId);

            if (!posts.Any(p => p.Id == Input.ParentPostId.Value))
            {
                ModelState.AddModelError(
                    "Input.ParentPostId", "Invalid parent post.");
            }
        }

        if (string.IsNullOrWhiteSpace(Input.Content))
        {
            ModelState.AddModelError(
                "Input.Content", "Reply cannot be empty.");
        }

        if (!ModelState.IsValid)
        {
            return await OnGetAsync(threadId);
        }

        var post = new Post
        {
            Title = string.Empty,
            Content = Input.Content.Trim(),
            DiscussionThreadId = threadId,
            ParentPostId = Input.ParentPostId,
            ApplicationUserId = userId
        };

        try
        {
            await _postService.AddAsync(post);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                "", "Unable to save your reply.");

            return await OnGetAsync(threadId);
        }

        return RedirectToPage("/Discussions/Details",
            new { threadId });
    }

    public async Task<IActionResult> OnPostDeleteThreadAsync(int threadId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (User.Identity?.IsAuthenticated != true ||
            string.IsNullOrEmpty(userId))
            return Challenge();

        var thread = await _threadService.GetAsync(threadId);

        if (thread == null)
            return NotFound();

        if (!await _authorizationService.CanEditAsync(User, thread))
            return Forbid();

        if (!await _threadService.DeleteAsync(threadId, userId))
            return NotFound();

        return RedirectToPage("/Forums/Details",
            new { id = thread.ForumId });
    }

    public async Task<IActionResult> OnPostDeletePostAsync(
        int threadId, int postId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (User.Identity?.IsAuthenticated != true ||
            string.IsNullOrEmpty(userId))
            return Challenge();

        var post = await _postService.GetAsync(postId);

        if (post == null || post.DiscussionThreadId != threadId)
            return NotFound();

        if (!await _authorizationService.CanEditAsync(User, post))
            return Forbid();

        if (!await _postService.DeleteAsync(postId, userId))
            return NotFound();

        return RedirectToPage("/Discussions/Details",
            new { threadId });
    }
}
