namespace Forum.Application.Dtos;

public class AnswerDto
{
    public int AnswerId { get; set; }
    public int AuthorUserId { get; set; }
    public string Content { get; set; } = null!;
    public string AuthorName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int Score { get; set; }
    public bool IsAccepted { get; set; }
    public List<CommentTreeDto> Comments { get; set; } = new();
}
