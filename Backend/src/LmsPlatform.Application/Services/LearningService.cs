using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.StudentCourses;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class LearningService : ILearningService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;

    public LearningService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _clock = clock;
    }

    public async Task<LearnDto> GetLearnAsync(int courseId, CancellationToken ct = default)
    {
        var sid = _current.UserId;

        // غير المنشور لا يظهر للطلاب مطلقًا
        var course = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == courseId && c.IsPublished)
            .Select(c => new
            {
                c.Id,
                c.Title,
                Sections = c.Sections.OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                    .Select(s => new
                    {
                        s.Id,
                        s.Title,
                        Lessons = s.Lessons.OrderBy(l => l.SortOrder).ThenBy(l => l.Id)
                            .Select(l => new
                            {
                                l.Id,
                                l.Title,
                                l.LessonType,
                                l.ContentUrl,
                                l.TextContent,
                                l.DurationSeconds
                            }).ToList()
                    }).ToList(),
                Quizzes = c.Quizzes.Where(q => q.IsPublished)
                    .OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
                    .Select(q => new { q.Id, q.Title, q.SectionId, q.MaxAttempts }).ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        var enrollment = await _db.Enrollments
            .FirstOrDefaultAsync(e => e.StudentId == sid && e.CourseId == courseId, ct)
            ?? throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");

        var progress = await _db.LessonProgresses.AsNoTracking()
            .Where(p => p.EnrollmentId == enrollment.Id)
            .ToDictionaryAsync(p => p.LessonId, p => new { p.IsCompleted, p.LastPositionSeconds }, ct);

        var quizIds = course.Quizzes.Select(q => q.Id).ToList();
        var attempts = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.StudentId == sid && quizIds.Contains(a.QuizId))
            .GroupBy(a => a.QuizId)
            .Select(g => new { QuizId = g.Key, Count = g.Count(), Passed = g.Any(a => a.IsPassed == true) })
            .ToDictionaryAsync(x => x.QuizId, ct);

        LearnQuizDto ToQuiz(int id, string title, int? maxAttempts)
        {
            attempts.TryGetValue(id, out var a);
            return new LearnQuizDto
            {
                Id = id,
                Title = title,
                IsPassed = a?.Passed ?? false,
                AttemptsLeft = maxAttempts is null ? null : Math.Max(0, maxAttempts.Value - (a?.Count ?? 0))
            };
        }

        var dto = new LearnDto
        {
            CourseId = course.Id,
            Title = course.Title,
            ProgressPercent = enrollment.ProgressPercent
        };

        foreach (var s in course.Sections)
        {
            var section = new LearnSectionDto { Id = s.Id, Title = s.Title };

            foreach (var l in s.Lessons)
            {
                progress.TryGetValue(l.Id, out var p);
                var video = l.LessonType == LessonType.Video ? VideoUrl.TryParse(l.ContentUrl) : null;

                section.Lessons.Add(new LearnLessonDto
                {
                    Id = l.Id,
                    Title = l.Title,
                    LessonType = l.LessonType,
                    ContentUrl = l.LessonType switch
                    {
                        LessonType.Video => l.ContentUrl,
                        LessonType.Pdf => l.ContentUrl == null ? null : $"/api/student/lessons/{l.Id}/file",
                        _ => null
                    },
                    TextContent = l.LessonType == LessonType.Text ? l.TextContent : null,
                    DurationSeconds = l.DurationSeconds,
                    IsCompleted = p?.IsCompleted ?? false,
                    LastPositionSeconds = p?.LastPositionSeconds ?? 0,
                    VideoProvider = video?.ProviderName,
                    VideoId = video?.VideoId,
                    EmbedUrl = video?.EmbedUrl
                });
            }

            section.Quizzes = course.Quizzes.Where(q => q.SectionId == s.Id)
                .Select(q => ToQuiz(q.Id, q.Title, q.MaxAttempts)).ToList();

            dto.Sections.Add(section);
        }

        dto.GeneralQuizzes = course.Quizzes.Where(q => q.SectionId == null)
            .Select(q => ToQuiz(q.Id, q.Title, q.MaxAttempts)).ToList();

        // نقطة الاستكمال: أول درس لم يكتمل، أو آخر درس لو أكمل الكل
        var all = dto.Sections.SelectMany(x => x.Lessons).ToList();
        dto.ResumeLessonId = (all.FirstOrDefault(l => !l.IsCompleted) ?? all.LastOrDefault())?.Id;

        enrollment.LastAccessedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        return dto;
    }

    public async Task<StudentHomeDto> GetHomeAsync(CancellationToken ct = default)
    {
        var sid = _current.UserId;
        var dto = new StudentHomeDto();

        var last = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == sid && e.Course.IsPublished)
            .OrderByDescending(e => e.LastAccessedAt ?? e.EnrolledAt)
            .Select(e => new
            {
                EnrollmentId = e.Id,
                e.CourseId,
                e.Course.Title,
                e.Course.ThumbnailUrl,
                e.ProgressPercent
            })
            .FirstOrDefaultAsync(ct);

        if (last is not null)
        {
            var resume = await _db.Lessons.AsNoTracking()
                .Where(l => l.Section.CourseId == last.CourseId
                            && !_db.LessonProgresses.Any(p => p.EnrollmentId == last.EnrollmentId
                                                              && p.LessonId == l.Id && p.IsCompleted))
                .OrderBy(l => l.Section.SortOrder).ThenBy(l => l.Section.Id)
                .ThenBy(l => l.SortOrder).ThenBy(l => l.Id)
                .Select(l => (int?)l.Id)
                .FirstOrDefaultAsync(ct);

            dto.LastCourse = new HomeCourseDto
            {
                CourseId = last.CourseId,
                Title = last.Title,
                ThumbnailUrl = last.ThumbnailUrl,
                ProgressPercent = last.ProgressPercent,
                ResumeLessonId = resume
            };
        }

        dto.AvailableCertificates = await _db.Certificates.AsNoTracking()
            .CountAsync(c => c.StudentId == sid && c.Status == CertificateStatus.Available, ct);

        // كورسات منتهية لم تُقيَّم بعد
        dto.PendingReviews = await _db.Enrollments.AsNoTracking()
            .CountAsync(e => e.StudentId == sid && e.CompletedAt != null
                             && e.Course.IsPublished
                             && !_db.CourseReviews.Any(r => r.EnrollmentId == e.Id), ct);

        dto.UnreadNotifications = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == sid && !n.IsRead, ct);

        dto.UnreadMessages = await _db.Conversations.AsNoTracking()
            .Where(c => c.StudentId == sid)
            .SumAsync(c => c.StudentUnreadCount, ct);

        return dto;
    }
}