namespace Forum.Web.Models;

public class CommentInputModel
{
    public int AnswerId { get; set; }
    public int QuestionId { get; set; }
    public int? ParentCommentId { get; set; }
    public string? Content { get; set; }
}
