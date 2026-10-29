using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.StudentCourses;
using LmsPlatform.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;

    public EnrollmentService(IAppDbContext db, ICurrentUser current)
    {
        _db = db;
        _current = current;
    }

    public async Task<PagedResult<ExploreItemDto>> ExploreAsync(string? search, int page, int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var sid = _current.UserId;

        var levelId = await GetStudentLevelAsync(sid, ct);
        if (levelId is null)
            return new PagedResult<ExploreItemDto> { Page = page, PageSize = pageSize };

        // مستوى الطالب + منشور فقط. الفلترة هنا في السيرفر
        var q = _db.Courses.AsNoTracking().Where(c => c.IsPublished && c.LevelId == levelId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(c => c.Title.Contains(s) || (c.ShortDescription != null && c.ShortDescription.Contains(s)));
        }

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderBy(c => c.SortOrder).ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new ExploreItemDto
            {
                Id = c.Id,
                Title = c.Title,
                ShortDescription = c.ShortDescription,
                ThumbnailUrl = c.ThumbnailUrl,
                LevelName = c.Level.Name,
                LessonsCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                QuizzesCount = c.Quizzes.Count(qz => qz.IsPublished),
                IsEnrolled = c.Enrollments.Any(e => e.StudentId == sid),
                ProgressPercent = c.Enrollments.Where(e => e.StudentId == sid)
                    .Select(e => (decimal?)e.ProgressPercent).FirstOrDefault()
            })
            .ToListAsync(ct);

        return new PagedResult<ExploreItemDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<StudentCourseDetailsDto> GetCourseDetailsAsync(int courseId, CancellationToken ct = default)
    {
        var sid = _current.UserId;
        var levelId = await GetStudentLevelAsync(sid, ct);

        var dto = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == courseId && c.IsPublished)
            .Select(c => new StudentCourseDetailsDto
            {
                Id = c.Id,
                Title = c.Title,
                ShortDescription = c.ShortDescription,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailUrl,
                LevelId = c.LevelId,
                LevelName = c.Level.Name,
                LessonsCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                QuizzesCount = c.Quizzes.Count(q => q.IsPublished),
                IsEnrolled = c.Enrollments.Any(e => e.StudentId == sid),
                ProgressPercent = c.Enrollments.Where(e => e.StudentId == sid)
                    .Select(e => (decimal?)e.ProgressPercent).FirstOrDefault(),
                Sections = c.Sections.OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                    .Select(s => new StudentSectionOutlineDto
                    {
                        Id = s.Id,
                        Title = s.Title,
                        Lessons = s.Lessons.OrderBy(l => l.SortOrder).ThenBy(l => l.Id)
                            .Select(l => new StudentLessonOutlineDto
                            {
                                Id = l.Id,
                                Title = l.Title,
                                LessonType = l.LessonType,
                                DurationSeconds = l.DurationSeconds
                            }).ToList(),
                        Quizzes = s.Quizzes.Where(q => q.IsPublished)
                            .OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
                            .Select(q => new StudentQuizOutlineDto { Id = q.Id, Title = q.Title })
                            .ToList()
                    }).ToList(),
                GeneralQuizzes = c.Quizzes.Where(q => q.SectionId == null && q.IsPublished)
                    .OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
                    .Select(q => new StudentQuizOutlineDto { Id = q.Id, Title = q.Title })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        // المسجَّل يبقى كورسه متاحًا حتى لو تغيّر مستواه
        if (!dto.IsEnrolled && dto.LevelId != levelId)
            throw new ForbiddenException(ErrorCodes.LevelMismatch, "هذا الكورس ليس من مستواك الدراسي");

        return dto;
    }

    public async Task<IReadOnlyList<MyCourseDto>> GetMyCoursesAsync(CancellationToken ct = default)
    {
        var sid = _current.UserId;

        return await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == sid && e.Course.IsPublished)
            .OrderByDescending(e => e.LastAccessedAt ?? e.EnrolledAt)
            .Select(e => new MyCourseDto
            {
                CourseId = e.CourseId,
                Title = e.Course.Title,
                ThumbnailUrl = e.Course.ThumbnailUrl,
                LevelName = e.Course.Level.Name,
                ProgressPercent = e.ProgressPercent,
                EnrolledAt = e.EnrolledAt,
                LastAccessedAt = e.LastAccessedAt,
                CompletedAt = e.CompletedAt,
                IsCompleted = e.CompletedAt != null
            })
            .ToListAsync(ct);
    }

    private async Task<int?> GetStudentLevelAsync(int studentId, CancellationToken ct)
        => await _db.Users.AsNoTracking()
            .Where(u => u.Id == studentId)
            .Select(u => u.LevelId)
            .FirstOrDefaultAsync(ct);
}