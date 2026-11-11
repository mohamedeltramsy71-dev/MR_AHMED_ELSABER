using System.Security.Cryptography;
using System.Text;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.DTOs.StudentCourses;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Application.Services;

public class CourseAccessService : ICourseAccessService
{
    private const int MaxGenerateTries = 10;

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly INotificationService _notifications;
    private readonly ILogger<CourseAccessService> _logger;
    private readonly AttemptTracker _tracker;

    public CourseAccessService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock,
        INotificationService notifications, IMemoryCache cache, IOptions<CourseCodeOptions> options,
        ILogger<CourseAccessService> logger)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _notifications = notifications;
        _logger = logger;
        _tracker = new AttemptTracker(cache,
            options.Value.MaxFailedAttempts,
            TimeSpan.FromMinutes(options.Value.LockMinutes));
    }

    public async Task<string> GenerateUniqueCodeAsync(CancellationToken ct = default)
    {
        for (var i = 0; i < MaxGenerateTries; i++)
        {
            var code = CourseCode.Generate();
            var taken = await _db.Courses.IgnoreQueryFilters().AnyAsync(c => c.AccessCode == code, ct);
            if (!taken) return code;
        }

        throw new InvalidOperationException("تعذّر توليد كود دخول فريد");
    }

    public async Task<AccessCodeDto> RegenerateAsync(int courseId, CancellationToken ct = default)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == courseId, ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        if (course.TeacherId != _current.UserId)
            throw new ForbiddenException();

        course.AccessCode = await GenerateUniqueCodeAsync(ct);
        course.AccessCodeUpdatedAt = _clock.UtcNow;
        course.UpdatedAt = course.AccessCodeUpdatedAt;
        await _db.SaveChangesAsync(ct);

        return new AccessCodeDto
        {
            AccessCode = CourseCode.Format(course.AccessCode),
            AccessCodeUpdatedAt = course.AccessCodeUpdatedAt
        };
    }

    public async Task<EnrollResultDto> JoinAsync(int? courseId, string accessCode, CancellationToken ct = default)
    {
        var studentId = _current.UserId;
        var key = $"join-fail:{studentId}";
        var now = _clock.UtcNow;

        _tracker.EnsureNotLocked(key, now);

        var code = CourseCode.Normalize(accessCode);

        var student = await _db.Users.AsNoTracking()
            .Where(u => u.Id == studentId)
            .Select(u => new { u.LevelId, u.Role, u.FullName })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("المستخدم غير موجود");

        // المدرس لا يمكنه الانضمام كطالب
        if (student.Role != UserRole.Student) throw new ForbiddenException();

        Course course;
        if (courseId is null)
        {
            // "انضم بكود": السيرفر يحدد الكورس من الكود، والمنشور فقط (غير ذلك = كود غير صحيح)
            course = await _db.Courses.FirstOrDefaultAsync(c => c.AccessCode == code && c.IsPublished, ct)
                     ?? throw InvalidCode(key, now, studentId, null);
        }
        else
        {
            course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == courseId, ct)
                     ?? throw new NotFoundException("الكورس غير موجود");
        }

        // مسجَّل بالفعل: يُعاد التسجيل القائم دون إشعار مكرر
        var existingId = await FindEnrollmentIdAsync(studentId, course.Id, ct);
        if (existingId != 0)
            return new EnrollResultDto { EnrollmentId = existingId, CourseId = course.Id, AlreadyEnrolled = true };

        // الترتيب: منشور ← مستوى الطالب ← الكود
        if (!course.IsPublished)
            throw new ConflictException(ErrorCodes.CourseNotPublished, "الكورس غير منشور");

        if (student.LevelId != course.LevelId)
            throw new ForbiddenException(ErrorCodes.LevelMismatch, "هذا الكورس ليس من مستواك الدراسي");

        if (courseId is not null && !CodesMatch(course.AccessCode, code))
            throw InvalidCode(key, now, studentId, course.Id);

        var enrollment = new Enrollment { StudentId = studentId, CourseId = course.Id, EnrolledAt = now };
        _db.Enrollments.Add(enrollment);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // سباق: طلبان متزامنان لنفس الانضمام، الفهرس الفريد يمنع التكرار
            _db.Enrollments.Remove(enrollment);

            var dupId = await FindEnrollmentIdAsync(studentId, course.Id, ct);
            if (dupId != 0)
                return new EnrollResultDto { EnrollmentId = dupId, CourseId = course.Id, AlreadyEnrolled = true };
            throw;
        }

        _tracker.Reset(key);

        // إشعار المدرس (موقع + إيميل) بانضمام الطالب، مرة واحدة فقط
        var (title, body) = NotificationTexts.StudentEnrolled(student.FullName, course.Title);
        await _notifications.NotifyAsync(course.TeacherId, NotificationType.StudentEnrolled, title, body,
            relatedEntityType: "Course", relatedEntityId: course.Id,
            actionUrl: $"/teacher/courses/{course.Id}?tab=students",
            sendEmail: true, emailTemplate: "StudentEnrolled", ct: ct);

        return new EnrollResultDto { EnrollmentId = enrollment.Id, CourseId = course.Id, AlreadyEnrolled = false };
    }

    // ---------- Helpers ----------

    private async Task<int> FindEnrollmentIdAsync(int studentId, int courseId, CancellationToken ct)
        => await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.CourseId == courseId)
            .Select(e => e.Id)
            .FirstOrDefaultAsync(ct);

    private AppException InvalidCode(string key, DateTime now, int studentId, int? courseId)
    {
        var left = _tracker.RegisterFailure(key, now);

        // نسجّل المحاولة الفاشلة بدون الكود نفسه
        _logger.LogWarning("Failed course join attempt. StudentId: {StudentId}, CourseId: {CourseId}, AttemptsLeft: {Left}",
            studentId, courseId, left);

        return new AppException(ErrorCodes.InvalidAccessCode, "كود الدخول غير صحيح", 400,
            new Dictionary<string, object?> { ["attemptsLeft"] = left });
    }

    private static bool CodesMatch(string expected, string actual)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
}