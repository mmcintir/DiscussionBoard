using System.Security.Claims;
using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace DiscussionBoard.Pages
{
    [Authorize(Roles = ApplicationRoles.Admin)]
    public class CreateModel : PageModel
    {
        private readonly ForumService _forumService;
        private readonly ILogger<CreateModel> _logger;

        public CreateModel(ForumService forumService, ILogger<CreateModel> logger)
        {
            _forumService = forumService;
            _logger = logger;
        }

        [BindProperty]
        public ForumInput Input { get; set; } = new ForumInput();
        public int ForumId { get; set; }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            Forum forum;
            try
            {
                forum = new Forum()
                {
                    Name = Input.Name,
                    Description = Input.Description,
                    DiscussionThreads = new List<DiscussionThread>()
                };
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to create forum");
                ViewData["Error"] = "Failed to create forum";
                return Page();
            }

            try
            {
                await _forumService.AddAsync(forum);
            }
            catch(Exception e)
            {
                _logger.LogError(e, "Failed to add forum {Name}", Input.Name);
                ViewData["Error"] = "Failed to create forum";
                return Page();
            }

            _logger.LogInformation("Forum {ForumId} created successfully by {User}", forum.Id, User.FindFirstValue(ClaimTypes
                .NameIdentifier));
            return RedirectToPage("/Forums/Details", new { id = forum.Id });
        }

    }
}
