using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace DiscussionBoard.Models
{
    [BindProperties]
    public class ThreadValidationModel
    {
        [Required]
        [MinLength(3)]
        [MaxLength(160)]
        public string Title { get; set; } = "";

        [Required]
        [MinLength(1)]
        [MaxLength(10000)]
        public string Content { get; set; } = "";
    }
}
