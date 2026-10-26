using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Interfaces;

public interface ISectionService
{
    Task<SectionDto> CreateAsync(int courseId, UpsertSectionRequest request, CancellationToken ct = default);
    Task<SectionDto> UpdateAsync(int id, UpsertSectionRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task ReorderAsync(int courseId, IReadOnlyList<ReorderItem> items, CancellationToken ct = default);
}