using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Interfaces;

public interface ICourseAccessService
{
    /// كود فريد غير مستخدم (يشمل الكورسات المحذوفة لأن الفهرس الفريد يشملها)
    Task<string> GenerateUniqueCodeAsync(CancellationToken ct = default);

    /// تجديد كود الكورس (للمدرس صاحب الكورس)
    Task<AccessCodeDto> RegenerateAsync(int courseId, CancellationToken ct = default);

    // JoinAsync يُضاف مع تجربة الطالب (دفعة 5)
}