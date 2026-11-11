using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Interfaces;

public interface ICourseService
{
    Task<PagedResult<CourseListItemDto>> SearchAsync(CourseFilter filter, CancellationToken ct = default);
    Task<CourseDetailsDto> CreateAsync(CreateCourseRequest request, CancellationToken ct = default);
    Task<CourseDetailsDto> GetAsync(int id, CancellationToken ct = default);
    Task<CourseDetailsDto> UpdateAsync(int id, UpdateCourseRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task PublishAsync(int id, CancellationToken ct = default);
    Task UnpublishAsync(int id, CancellationToken ct = default);
    Task UpdateSettingsAsync(int id, CourseSettingsRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<CourseStudentDto>> GetStudentsAsync(int id, CancellationToken ct = default);
    // SetThumbnailAsync يُضاف مع رفع الملفات (دفعة 4)
}