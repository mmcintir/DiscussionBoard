using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Discussions
{
    [Authorize]
    public class ThreadEditModel : PageModel
    {
        private readonly DiscussionThreadService _threadService;
        private readonly IApplicationAuthorizationService _authorizationService;
        private readonly ILogger<ThreadEditModel> _logger;

        public ThreadEditModel(DiscussionThreadService threadService,
            IApplicationAuthorizationService authorizationService,
            ILogger<ThreadEditModel> logger)
        {
            _threadService = threadService;
            _authorizationService = authorizationService;
            _logger = logger;
        }

        [BindProperty]
        public DiscussionEditViewModel Input { get; set; } = new DiscussionEditViewModel();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var thread = await _threadService.GetAsync(id);

            if (thread == null)
            {
                ViewData["Error"] = "Thread not found";
                return NotFound();
            }

            if (!await _authorizationService.CanEditAsync(User, thread))
            {
                _logger.LogWarning(
                    "Edit denied for discussion thread {ThreadId}: user {UserId} is not the owner or an admin",
                    thread.Id, User.FindFirstValue(ClaimTypes.NameIdentifier));
                return Forbid();
            }

            Input.Title = thread.Title;
            Input.Content = thread.Content;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            var thread = await _threadService.GetAsync(id);

            if (thread == null)
            {
                ViewData["Error"] = "Thread not found";
                return NotFound();
            }

            if (!await _authorizationService.CanEditAsync(User, thread))
            {
                _logger.LogWarning(
                    "Edit denied for discussion thread {ThreadId}: user {UserId} is not the owner or an admin",
                    thread.Id, User.FindFirstValue(ClaimTypes.NameIdentifier));
                return Forbid();
            }

            thread.Title = Input.Title;
            thread.Content = Input.Content;
            try
            {
                await _threadService.UpdateAsync(thread);
            }
            catch (Exception e)
            {
                ViewData["Error"] = "Error updating thread";
                Console.WriteLine(e);
            }
            return RedirectToPage("/Discussions/Details", new { threadId = thread.Id });
        }
    }
}
