using LmsPlatform.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Common;

public static class CourseProgressCalculator
{
    /// يعدّل ProgressPercent لكل المسجلين في الكورس (الاستدعاء يحفظ بـ SaveChanges)
    public static async Task RecalculateCourseAsync(IAppDbContext db, int courseId, CancellationToken ct)
    {
        var enrollments = await db.Enrollments.Where(e => e.CourseId == courseId).ToListAsync(ct);
        if (enrollments.Count == 0) return;

        var total = await db.Lessons.CountAsync(l => l.Section.CourseId == courseId, ct);

        var done = await db.LessonProgresses
            .Where(p => p.Enrollment.CourseId == courseId && p.IsCompleted)
            .GroupBy(p => p.EnrollmentId)
            .Select(g => new { EnrollmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.EnrollmentId, x => x.Count, ct);

        foreach (var e in enrollments)
        {
            done.TryGetValue(e.Id, out var count);
            e.ProgressPercent = total == 0 ? 0 : Math.Round(count * 100m / total, 2);
        }
    }
}