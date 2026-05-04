namespace Forum.Application.Dtos;

public class QuestionListItemDto
{
    public int QuestionId { get; set; }
    public string Title { get; set; } = null!;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public List<int> TagIds { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public int AnswerCount { get; set; }
    public int ViewCount { get; set; }
}
