using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.StudentCourses;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class ProgressService : IProgressService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly ICertificateService _certificates;
    private readonly INotificationService _notifications;

    public ProgressService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock,
        ICertificateService certificates, INotificationService notifications)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _certificates = certificates;
        _notifications = notifications;
    }

    public async Task<LessonCompleteResultDto> CompleteLessonAsync(int lessonId, CancellationToken ct = default)
    {
        var (enrollment, _) = await GetEnrollmentForLessonAsync(lessonId, ct);
        var now = _clock.UtcNow;

        var progress = await _db.LessonProgresses
            .FirstOrDefaultAsync(p => p.EnrollmentId == enrollment.Id && p.LessonId == lessonId, ct);

        if (progress is null)
        {
            progress = new LessonProgress { EnrollmentId = enrollment.Id, LessonId = lessonId };
            _db.LessonProgresses.Add(progress);
        }

        if (!progress.IsCompleted)
        {
            progress.IsCompleted = true;
            progress.CompletedAt = now;
        }

        enrollment.LastAccessedAt = now;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // سباق: طلبان متزامنان لنفس الدرس، الفهرس الفريد يمنع التكرار
            var done = await _db.LessonProgresses.AsNoTracking().AnyAsync(
                p => p.EnrollmentId == enrollment.Id && p.LessonId == lessonId && p.IsCompleted, ct);
            if (!done) throw;

            return await BuildResultAsync(enrollment.Id, lessonId, ct);
        }

        await RecalculateAsync(enrollment.Id, ct);
        await EvaluateCompletionAsync(enrollment.Id, ct);

        return await BuildResultAsync(enrollment.Id, lessonId, ct);
    }

    public async Task SavePositionAsync(int lessonId, int seconds, CancellationToken ct = default)
    {
        var (enrollment, type) = await GetEnrollmentForLessonAsync(lessonId, ct);

        if (type != LessonType.Video)
            throw new ValidationFailedException("lessonId", "حفظ الموضع متاح لدروس الفيديو فقط");

        var progress = await _db.LessonProgresses
            .FirstOrDefaultAsync(p => p.EnrollmentId == enrollment.Id && p.LessonId == lessonId, ct);

        var created = progress is null;
        if (created)
        {
            progress = new LessonProgress { EnrollmentId = enrollment.Id, LessonId = lessonId };
            _db.LessonProgresses.Add(progress);
        }

        progress!.LastPositionSeconds = seconds;
        enrollment.LastAccessedAt = _clock.UtcNow;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (created)
        {
            // سباق على إنشاء الصف؛ الموضع يُحفظ في النداء التالي (كل بضع ثوانٍ)
        }
    }

    public async Task RecalculateAsync(int enrollmentId, CancellationToken ct = default)
    {
        var enrollment = await _db.Enrollments.FirstOrDefaultAsync(e => e.Id == enrollmentId, ct)
            ?? throw new NotFoundException("التسجيل غير موجود");

        var total = await _db.Lessons.CountAsync(l => l.Section.CourseId == enrollment.CourseId, ct);
        var done = await _db.LessonProgresses.CountAsync(
            p => p.EnrollmentId == enrollmentId && p.IsCompleted, ct);

        enrollment.ProgressPercent = ProgressRules.Percent(done, total);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> EvaluateCompletionAsync(int enrollmentId, CancellationToken ct = default)
    {
        var enrollment = await _db.Enrollments.FirstOrDefaultAsync(e => e.Id == enrollmentId, ct)
            ?? throw new NotFoundException("التسجيل غير موجود");

        // بعد الإنهاء يبقى منتهيًا (حتى لو أُضيف محتوى لاحقًا)، ونتأكد أن الشهادة صدرت
        if (enrollment.CompletedAt != null)
        {
            await _certificates.IssueIfEligibleAsync(enrollmentId, ct);
            return true;
        }

        var total = await _db.Lessons.CountAsync(l => l.Section.CourseId == enrollment.CourseId, ct);
        var done = await _db.LessonProgresses.CountAsync(
            p => p.EnrollmentId == enrollmentId && p.IsCompleted, ct);

        var requiredQuizIds = await _db.Quizzes
            .Where(q => q.CourseId == enrollment.CourseId && q.IsPublished && q.IsRequiredForCertificate)
            .Select(q => q.Id)
            .ToListAsync(ct);

        // أعلى نتيجة للطالب: يكفي أن تكون إحدى المحاولات ناجحة
        var passedQuizIds = requiredQuizIds.Count == 0
            ? new List<int>()
            : await _db.QuizAttempts
                .Where(a => a.StudentId == enrollment.StudentId
                            && requiredQuizIds.Contains(a.QuizId)
                            && a.IsPassed == true)
                .Select(a => a.QuizId)
                .Distinct()
                .ToListAsync(ct);

        if (!ProgressRules.IsCourseCompleted(total, done, requiredQuizIds, passedQuizIds))
            return false;

        enrollment.CompletedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        await _certificates.IssueIfEligibleAsync(enrollmentId, ct);

        // إشعار الطالب (موقع + إيميل) بطلب تقييم الكورس: مرة واحدة فقط عند لحظة الإنهاء
        var courseTitle = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == enrollment.CourseId)
            .Select(c => c.Title)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

        var (title, body) = NotificationTexts.ReviewRequested(courseTitle);
        await _notifications.NotifyAsync(enrollment.StudentId, NotificationType.ReviewRequested, title, body,
            relatedEntityType: "Course", relatedEntityId: enrollment.CourseId,
            actionUrl: $"/student/courses/{enrollment.CourseId}/review",
            sendEmail: true, emailTemplate: "ReviewRequested", ct: ct);

        return true;
    }

    // ---------- Helpers ----------

    private async Task<(Enrollment Enrollment, LessonType Type)> GetEnrollmentForLessonAsync(
        int lessonId, CancellationToken ct)
    {
        var sid = _current.UserId;

        var lesson = await _db.Lessons.AsNoTracking()
            .Where(l => l.Id == lessonId)
            .Select(l => new
            {
                l.LessonType,
                CourseId = l.Section.CourseId,
                Published = l.Section.Course.IsPublished
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الدرس غير موجود");

        // غير المنشور لا يظهر للطلاب مطلقًا
        if (!lesson.Published) throw new NotFoundException("الدرس غير موجود");

        var enrollment = await _db.Enrollments
            .FirstOrDefaultAsync(e => e.StudentId == sid && e.CourseId == lesson.CourseId, ct)
            ?? throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");

        return (enrollment, lesson.LessonType);
    }

    private async Task<LessonCompleteResultDto> BuildResultAsync(int enrollmentId, int lessonId, CancellationToken ct)
    {
        var e = await _db.Enrollments.AsNoTracking()
            .Where(x => x.Id == enrollmentId)
            .Select(x => new { x.ProgressPercent, Completed = x.CompletedAt != null })
            .FirstAsync(ct);

        var hasCertificate = await _db.Certificates.AsNoTracking()
            .AnyAsync(c => c.EnrollmentId == enrollmentId, ct);

        return new LessonCompleteResultDto
        {
            LessonId = lessonId,
            ProgressPercent = e.ProgressPercent,
            CourseCompleted = e.Completed,
            CertificateAvailable = hasCertificate
        };
    }
}