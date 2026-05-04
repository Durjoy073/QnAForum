using System.ComponentModel.DataAnnotations;

namespace Forum.Web.Models;

public class AnswerEditViewModel
{
    public int AnswerId { get; set; }
    public int QuestionId { get; set; }

    [Required]
    public string Content { get; set; } = null!;
}
