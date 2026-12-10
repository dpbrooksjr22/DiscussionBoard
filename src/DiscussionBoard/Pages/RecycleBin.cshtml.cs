using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages;

[Authorize]
public class RecycleBinModel : PageModel
{
    private readonly DiscussionThreadService _threadService;
    private readonly PostService _postService;
    private readonly IApplicationAuthorizationService _authorizationService;

    public RecycleBinModel(
        DiscussionThreadService threadService,
        PostService postService,
        IApplicationAuthorizationService authorizationService)
    {
        _threadService = threadService;
        _postService = postService;
        _authorizationService = authorizationService;
    }

    public List<DiscussionThread> DeletedThreads { get; set; } = new();

    public List<Post> DeletedPosts { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var isAdmin = User.IsInRole(ApplicationRoles.Admin);

        DeletedThreads = await _threadService.GetDeletedThreadsAsync(
            userId, isAdmin);

        DeletedPosts = await _postService.GetDeletedPostsAsync(
            userId, isAdmin);

        return Page();
    }

    public async Task<IActionResult> OnPostRestoreThreadAsync(int id)
    {
        var thread = await _threadService.GetDeletedAsync(id);

        if (thread == null)
            return NotFound();

        if (!await _authorizationService.CanEditAsync(User, thread))
            return Forbid();

        if (!await _threadService.RestoreAsync(id))
            return NotFound();

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRestorePostAsync(int id)
    {
        var post = await _postService.GetDeletedAsync(id);

        if (post == null)
            return NotFound();

        if (!await _authorizationService.CanEditAsync(User, post))
            return Forbid();

        if (!await _postService.RestoreAsync(id))
            return NotFound();

        return RedirectToPage();
    }
}
