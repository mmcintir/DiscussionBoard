using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.Models
{
    public class ForumInput
    {
        [Required]
        [StringLength(50, MinimumLength = 1)]
        public string Name { get; set; } = "";

        [Required]
        [StringLength(500, MinimumLength = 1)]
        public string Description { get; set; } = "";
    }
}
