namespace Forum.Application.Dtos;

public class TagDto
{
    public int TagId { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
}
