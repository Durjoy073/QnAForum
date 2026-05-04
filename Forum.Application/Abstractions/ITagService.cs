using Forum.Application.Dtos;

namespace Forum.Application.Abstractions;

public interface ITagService
{
    Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
