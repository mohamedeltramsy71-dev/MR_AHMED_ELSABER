using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.StudentCourses;

namespace LmsPlatform.Application.Interfaces;

public interface IEnrollmentService
{
    Task<PagedResult<ExploreItemDto>> ExploreAsync(string? search, int page, int pageSize, CancellationToken ct = default);
    Task<StudentCourseDetailsDto> GetCourseDetailsAsync(int courseId, CancellationToken ct = default);
    Task<IReadOnlyList<MyCourseDto>> GetMyCoursesAsync(CancellationToken ct = default);
    // GetLearnAsync و GetHomeAsync يأتيان مع مرحلة التعلّم والتقدّم
}