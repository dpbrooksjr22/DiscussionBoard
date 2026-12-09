using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages;

/// <summary>Displays current DiscussionBoard statistics on the home page.</summary>
/// <param name="statisticsService">The service that reads application counts.</param>
public class IndexModel(ApplicationStatisticsService statisticsService) : PageModel
{
    /// <summary>Gets the counts displayed on the home page.</summary>
    public ApplicationStatistics Statistics { get; private set; } = new(0, 0, 0, 0);

    /// <summary>Loads current counts when the home page is requested.</summary>
    /// <returns>A task that completes after the counts are loaded.</returns>
    public async Task OnGetAsync()
    {
        Statistics = await statisticsService.GetAsync();
    }
}
