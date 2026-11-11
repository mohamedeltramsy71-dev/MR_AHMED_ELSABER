using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.DTOs.StudentCourses;

namespace LmsPlatform.Application.Interfaces;

public interface ICourseAccessService
{
    /// كود فريد غير مستخدم (يشمل الكورسات المحذوفة لأن الفهرس الفريد يشملها)
    Task<string> GenerateUniqueCodeAsync(CancellationToken ct = default);

    /// تجديد كود الكورس (للمدرس صاحب الكورس)
    Task<AccessCodeDto> RegenerateAsync(int courseId, CancellationToken ct = default);

    /// انضمام الطالب الحالي بالكود. courseId = null يعني من خانة "انضم بكود"
    Task<EnrollResultDto> JoinAsync(int? courseId, string accessCode, CancellationToken ct = default);
}