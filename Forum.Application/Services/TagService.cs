using Forum.Application.Abstractions;
using Forum.Application.Dtos;
using Forum.Domain.Repositories;

namespace Forum.Application.Services;

public class TagService(IUnitOfWork unitOfWork) : ITagService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<IReadOnlyList<TagDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tags = await _unitOfWork.Tags.GetAllAsync();
        return tags
            .OrderBy(t => t.Name)
            .Select(t => new TagDto { TagId = t.TagId, Name = t.Name, Slug = t.Slug })
            .ToList();
    }
}
