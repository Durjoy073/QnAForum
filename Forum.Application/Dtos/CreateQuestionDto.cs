namespace Forum.Application.Dtos;

public class CreateQuestionDto
{
    public List<SelectOptionDto> Categories { get; set; } = new();
    public List<SelectOptionDto> Tags { get; set; } = new();
}
