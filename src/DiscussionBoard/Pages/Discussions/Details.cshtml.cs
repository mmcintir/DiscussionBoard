using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace DiscussionBoard.Pages.Discussions
{
    public class DetailsModel : PageModel
    {
        private readonly DiscussionThreadService _threadService;
        private readonly PostService _postService;
        private readonly ILogger<DetailsModel> _logger;

        public DetailsModel(DiscussionThreadService threadService, PostService postService, ILogger<DetailsModel> logger)
        {
            _threadService = threadService;
            _postService = postService;
            _logger = logger;
        }

        public DiscussionThread Discussion { get; set; }
        public List<PostTreeBuilder.Node> Nodes { get; set; }

        [BindProperty]
        public ReplyInputModel Input { get; set; } = new ReplyInputModel();

        public async Task OnGetAsync(int threadId)
        {
            var thread = await _threadService.GetAsync(threadId);
            if (thread == null)
            {
                ViewData["Error"] = "Thread not found";
                _logger.LogWarning("Discussion thread {ThreadId} not found", threadId);
                return;
            }

            Discussion = thread;
            Nodes = PostTreeBuilder.Build(await _postService.GetForThreadAsync(threadId));
        }

        public async Task<IActionResult> OnPostReplyAsync(int threadId)
        {
            if (await _threadService.GetAsync(threadId) == null)
            {
                _logger.LogWarning("Reply rejected: discussion thread {ThreadId} not found", threadId);
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Reply rejected for discussion thread {ThreadId}: invalid input", threadId);
                return RedirectToPage(new { threadId });
            }

            Post post = new Post
            {
                Title = "Reply",
                Content = Input.Content,
                DiscussionThreadId = threadId,
                ParentPostId = Input.ParentPostId,
                ApplicationUserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                CreatedAt = DateTimeOffset.UtcNow
            };

            try
            {
                await _postService.AddAsync(post);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to add post to discussion thread {ThreadId}", threadId);
                return RedirectToPage(new { threadId });
            }

            _logger.LogInformation(
                "Post {PostId} created in discussion thread {ThreadId} by user {UserId}",
                post.Id, threadId, post.ApplicationUserId);

            return RedirectToPage(new { threadId });
        }


    }
}
