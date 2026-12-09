using System.ComponentModel.DataAnnotations;
using DiscussionBoard.Authorization;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Forums;

[Authorize(Roles = ApplicationRoles.Admin)]
public class CreateModel : PageModel
{
    private readonly ForumService _forums;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(ForumService forums, ILogger<CreateModel> logger)
    {
        _forums = forums;
        _logger = logger;
    }
    [BindProperty, Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

   [BindProperty, StringLength(1000)]
    public string? Description { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var forum = await _forums.CreateAsync(Name, Description);
        _logger.LogInformation("Administrator created forum {ForumId}", forum.Id);
        return RedirectToPage("/Forums/Index");
    }
}