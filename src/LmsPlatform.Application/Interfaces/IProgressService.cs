using LmsPlatform.Application.DTOs.StudentCourses;

namespace LmsPlatform.Application.Interfaces;

public interface IProgressService
{
    Task<LessonCompleteResultDto> CompleteLessonAsync(int lessonId, CancellationToken ct = default);
    Task SavePositionAsync(int lessonId, int seconds, CancellationToken ct = default);
    Task RecalculateAsync(int enrollmentId, CancellationToken ct = default);

    /// يفحص شروط الإنهاء ويملأ CompletedAt. يرجّع true لو الكورس منتهٍ
    Task<bool> EvaluateCompletionAsync(int enrollmentId, CancellationToken ct = default);
}