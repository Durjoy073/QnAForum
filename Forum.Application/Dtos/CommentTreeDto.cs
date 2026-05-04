namespace Forum.Application.Dtos;

public class CommentTreeDto
{
    public int CommentId { get; set; }
    public int AuthorUserId { get; set; }
    public string Content { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<CommentTreeDto> Replies { get; set; } = new();
}
