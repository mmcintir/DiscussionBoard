using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions
{
    public class CreateModel : PageModel
    {
        private readonly DiscussionThreadService _threadService;
        private readonly ILogger<CreateModel> _logger;

        public CreateModel(DiscussionThreadService threadService, ILogger<CreateModel> logger)
        {
            _threadService = threadService;
            _logger = logger;
        }

        [BindProperty]
        public ThreadValidationModel Input { get; set; }
        public int ForumId { get; set; }

        public async Task<IActionResult> OnPostAsync(int forumId)
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }
            DiscussionThread thread;
            try
            {
                thread = new DiscussionThread()
                {
                    Title = Input.Title,
                    Content = Input.Content,
                    ForumId = forumId,
                    ApplicationUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                    CreatedAt = DateTimeOffset.UtcNow
                };
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to create thread in forum with Id {ForumId}", forumId);
                ViewData["Error"] = "Error adding thread";
                return Page();
            }
            try
            {
                await _threadService.AddAsync(thread);
            }
            catch (Exception)
            {
                ViewData["Error"] = "Error adding thread";
                return Page();
            }

            _logger.LogInformation(
                "Discussion thread {ThreadId} created in forum {ForumId} by user {UserId}",
                thread.Id, thread.ForumId, thread.ApplicationUserId);

            return RedirectToPage("/Discussions/Details", new { threadId = thread.Id });
        }
    }
}
