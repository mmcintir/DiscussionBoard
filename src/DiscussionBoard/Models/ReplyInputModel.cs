using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.Models
{
    public class ReplyInputModel
    {
        public int? ParentPostId { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 1)]
        public string Content { get; set; } = "";
    }
}
