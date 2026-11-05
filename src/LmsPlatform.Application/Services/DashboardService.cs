using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Dashboard;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class DashboardService : IDashboardService
{
    private const int LatestCount = 10;
    private const int TopCoursesCount = 5;

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;

    public DashboardService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _clock = clock;
    }

    public async Task<TeacherDashboardDto> GetTeacherDashboardAsync(CancellationToken ct = default)
    {
        var tid = _current.UserId;
        var today = _clock.UtcNow.Date;
        var from = today.AddDays(-29);

        var courses = _db.Courses.AsNoTracking().Where(c => c.TeacherId == tid);
        var enrollments = _db.Enrollments.AsNoTracking().Where(e => e.Course.TeacherId == tid);
        var reviews = _db.CourseReviews.AsNoTracking().Where(r => r.Course.TeacherId == tid);

        var dto = new TeacherDashboardDto();

        // ---- الإجماليات (استعلامات متتابعة: الـ DbContext لا يدعم التوازي) ----
        dto.Totals = new DashboardTotalsDto
        {
            Students = await _db.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Student, ct),
            Courses = await courses.CountAsync(ct),
            PublishedCourses = await courses.CountAsync(c => c.IsPublished, ct),
            Enrollments = await enrollments.CountAsync(ct),
            CertificatesClaimed = await _db.Certificates.AsNoTracking()
                .CountAsync(c => c.Course.TeacherId == tid && c.Status == CertificateStatus.Claimed, ct),
            PendingNotes = await _db.NoteRequests.AsNoTracking()
                .CountAsync(n => n.Course.TeacherId == tid && n.Status == NoteStatus.Pending, ct),
            UnreadMessages = (await UnreadCountsQuery.GetAsync(_db, tid, ct)).Messages,
            NewReviews = await reviews.CountAsync(r => r.TeacherSeenAt == null, ct),
            AverageRating = Round1(await reviews.AverageAsync(r => (double?)r.Rating, ct))
        };

        // ---- تسجيلات آخر 30 يومًا (الأيام الفاضية بصفر) ----
        var perDay = await enrollments
            .Where(e => e.EnrolledAt >= from)
            .GroupBy(e => e.EnrolledAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        dto.EnrollmentsLast30Days = DashboardRules.FillDailySeries(today, 30,
            perDay.ToDictionary(x => x.Day, x => x.Count));

        // ---- الطلاب لكل مستوى ----
        dto.StudentsPerLevel = await _db.Levels.AsNoTracking()
            .OrderBy(l => l.SortOrder).ThenBy(l => l.Id)
            .Select(l => new LevelCountDto
            {
                LevelName = l.Name,
                Count = l.Students.Count(s => s.Role == UserRole.Student)
            })
            .ToListAsync(ct);

        // ---- أكثر الكورسات إقبالًا ----
        dto.TopCourses = await courses
            .Select(c => new TopCourseDto { CourseId = c.Id, Title = c.Title, Enrollments = c.Enrollments.Count })
            .OrderByDescending(c => c.Enrollments).ThenBy(c => c.CourseId)
            .Take(TopCoursesCount)
            .ToListAsync(ct);

        // ---- أحدث النشاطات ----
        dto.LatestEnrollments = await enrollments
            .OrderByDescending(e => e.EnrolledAt).ThenByDescending(e => e.Id)
            .Take(LatestCount)
            .Select(e => new LatestEnrollmentDto
            {
                StudentName = e.Student.FullName,
                CourseTitle = e.Course.Title,
                At = e.EnrolledAt
            })
            .ToListAsync(ct);

        dto.LatestCertificates = await _db.Certificates.AsNoTracking()
            .Where(c => c.Course.TeacherId == tid && c.Status == CertificateStatus.Claimed)
            .OrderByDescending(c => c.ClaimedAt).ThenByDescending(c => c.Id)
            .Take(LatestCount)
            .Select(c => new LatestCertificateDto
            {
                StudentName = c.Student.FullName,
                CourseTitle = c.Course.Title,
                ClaimedAt = c.ClaimedAt
            })
            .ToListAsync(ct);

        var latestReviews = await reviews
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Take(LatestCount)
            .Select(r => new
            {
                r.Id,
                CourseTitle = r.Course.Title,
                r.Rating,
                r.IsAnonymous,
                StudentName = r.Student.FullName,
                r.CreatedAt,
                IsSeen = r.TeacherSeenAt != null
            })
            .ToListAsync(ct);

        // التقييم المجهول: لا اسم يخرج من السيرفر
        dto.LatestReviews = latestReviews.Select(r => new LatestReviewDto
        {
            Id = r.Id,
            CourseTitle = r.CourseTitle,
            Rating = r.Rating,
            StudentName = r.IsAnonymous ? null : r.StudentName,
            CreatedAt = r.CreatedAt,
            IsSeen = r.IsSeen
        }).ToList();

        return dto;
    }

    private static double? Round1(double? v) => v is null ? null : Math.Round(v.Value, 1);
}