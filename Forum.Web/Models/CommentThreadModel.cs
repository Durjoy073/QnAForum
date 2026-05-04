using Forum.Application.Dtos;

namespace Forum.Web.Models;

public class CommentThreadModel
{
    public int QuestionId { get; set; }
    public int AnswerId { get; set; }
    public int? CurrentUserForumUserId { get; set; }
    public List<CommentTreeDto> Comments { get; set; } = new();
}
