namespace Forum.Application.Dtos;

public class QuestionEditDto
{
    public int QuestionId { get; set; }
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public int CategoryId { get; set; }
    public List<int> SelectedTagIds { get; set; } = new();
    public List<SelectOptionDto> Categories { get; set; } = new();
    public List<SelectOptionDto> Tags { get; set; } = new();
}
