using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class CourseService : ICourseService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly ICourseAccessService _access;

    public CourseService(IAppDbContext db, ICurrentUser current,
        IDateTimeProvider clock, ICourseAccessService access)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _access = access;
    }

    public async Task<PagedResult<CourseListItemDto>> SearchAsync(CourseFilter f, CancellationToken ct = default)
    {
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 100);
        var teacherId = _current.UserId;

        var q = _db.Courses.AsNoTracking().Where(c => c.TeacherId == teacherId);

        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(c => c.Title.Contains(s));
        }
        if (f.LevelId.HasValue) q = q.Where(c => c.LevelId == f.LevelId);
        if (f.IsPublished.HasValue) q = q.Where(c => c.IsPublished == f.IsPublished);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CourseListItemDto
            {
                Id = c.Id,
                Title = c.Title,
                LevelId = c.LevelId,
                LevelName = c.Level.Name,
                ThumbnailUrl = c.ThumbnailUrl,
                IsPublished = c.IsPublished,
                LessonsCount = c.Sections.SelectMany(s => s.Lessons).Count(),
                QuizzesCount = c.Quizzes.Count,
                StudentsCount = c.Enrollments.Count,
                AverageRating = _db.CourseReviews
                    .Where(r => r.CourseId == c.Id)
                    .Average(r => (double?)r.Rating),
                AccessCode = c.AccessCode,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);

        foreach (var item in items)
        {
            item.AccessCode = CourseCode.Format(item.AccessCode);
            if (item.AverageRating.HasValue)
                item.AverageRating = Math.Round(item.AverageRating.Value, 1);
        }

        return new PagedResult<CourseListItemDto>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CourseDetailsDto> CreateAsync(CreateCourseRequest r, CancellationToken ct = default)
    {
        var level = await GetActiveLevelAsync(r.LevelId, ct);
        var now = _clock.UtcNow;

        var course = new Course
        {
            TeacherId = _current.UserId,
            LevelId = level.Id,
            Title = r.Title.Trim(),
            ShortDescription = NullIfEmpty(r.ShortDescription),
            Description = NullIfEmpty(r.Description),
            CertificateEnabled = r.CertificateEnabled,
            IsPublished = false,
            AccessCode = await _access.GenerateUniqueCodeAsync(ct),
            AccessCodeUpdatedAt = now
        };

        _db.Courses.Add(course);
        await _db.SaveChangesAsync(ct);

        return await GetAsync(course.Id, ct);
    }

    public async Task<CourseDetailsDto> GetAsync(int id, CancellationToken ct = default)
    {
        await EnsureOwnerAsync(id, ct);

        var dto = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CourseDetailsDto
            {
                Id = c.Id,
                Title = c.Title,
                LevelId = c.LevelId,
                LevelName = c.Level.Name,
                ShortDescription = c.ShortDescription,
                Description = c.Description,
                ThumbnailUrl = c.ThumbnailUrl,
                IsPublished = c.IsPublished,
                CertificateEnabled = c.CertificateEnabled,
                ReviewRequiredForCertificate = c.ReviewRequiredForCertificate,
                AccessCode = c.AccessCode,
                AccessCodeUpdatedAt = c.AccessCodeUpdatedAt,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                Sections = c.Sections.OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
                    .Select(s => new SectionDto
                    {
                        Id = s.Id,
                        Title = s.Title,
                        SortOrder = s.SortOrder,
                        Lessons = s.Lessons.OrderBy(l => l.SortOrder).ThenBy(l => l.Id)
                            .Select(l => new LessonDto
                            {
                                Id = l.Id,
                                Title = l.Title,
                                LessonType = l.LessonType,
                                ContentUrl = l.ContentUrl,
                                TextContent = l.TextContent,
                                DurationSeconds = l.DurationSeconds,
                                SortOrder = l.SortOrder
                            }).ToList(),
                        Quizzes = s.Quizzes.OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
                            .Select(q => new QuizSummaryDto
                            {
                                Id = q.Id,
                                Title = q.Title,
                                SectionId = q.SectionId,
                                IsPublished = q.IsPublished,
                                PassingPercent = q.PassingPercent,
                                IsRequiredForCertificate = q.IsRequiredForCertificate,
                                QuestionsCount = q.Questions.Count,
                                SortOrder = q.SortOrder
                            }).ToList()
                    }).ToList(),
                GeneralQuizzes = c.Quizzes.Where(q => q.SectionId == null)
                    .OrderBy(q => q.SortOrder).ThenBy(q => q.Id)
                    .Select(q => new QuizSummaryDto
                    {
                        Id = q.Id,
                        Title = q.Title,
                        SectionId = q.SectionId,
                        IsPublished = q.IsPublished,
                        PassingPercent = q.PassingPercent,
                        IsRequiredForCertificate = q.IsRequiredForCertificate,
                        QuestionsCount = q.Questions.Count,
                        SortOrder = q.SortOrder
                    }).ToList()
            })
            .FirstAsync(ct);

        dto.AccessCode = CourseCode.Format(dto.AccessCode);

        // مسار ملف PDF الخاص لا يُكشف؛ نعرض رابط الـ Endpoint بدله، وبيانات تضمين الفيديو تُحسب هنا
        foreach (var lesson in dto.Sections.SelectMany(s => s.Lessons))
        {
            if (lesson.LessonType == LessonType.Pdf && lesson.ContentUrl != null)
            {
                lesson.ContentUrl = $"/api/lessons/{lesson.Id}/file";
            }
            else if (lesson.LessonType == LessonType.Video)
            {
                var video = VideoUrl.TryParse(lesson.ContentUrl);
                lesson.VideoProvider = video?.ProviderName;
                lesson.VideoId = video?.VideoId;
                lesson.EmbedUrl = video?.EmbedUrl;
            }
        }
        return dto;
    }

    public async Task<CourseDetailsDto> UpdateAsync(int id, UpdateCourseRequest r, CancellationToken ct = default)
    {
        var course = await GetOwnedAsync(id, ct);
        var level = await GetActiveLevelAsync(r.LevelId, ct);

        course.Title = r.Title.Trim();
        course.LevelId = level.Id;
        course.ShortDescription = NullIfEmpty(r.ShortDescription);
        course.Description = NullIfEmpty(r.Description);
        course.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        return await GetAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var course = await GetOwnedAsync(id, ct);

        course.IsDeleted = true;
        course.IsPublished = false;
        course.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task PublishAsync(int id, CancellationToken ct = default)
    {
        var course = await GetOwnedAsync(id, ct);

        var hasLessons = await _db.Lessons.AnyAsync(l => l.Section.CourseId == id, ct);
        if (!hasLessons)
            throw new ValidationFailedException("course", "لا يمكن نشر كورس بدون درس واحد على الأقل");

        course.IsPublished = true;
        course.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task UnpublishAsync(int id, CancellationToken ct = default)
    {
        var course = await GetOwnedAsync(id, ct);

        course.IsPublished = false;
        course.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateSettingsAsync(int id, CourseSettingsRequest r, CancellationToken ct = default)
    {
        var course = await GetOwnedAsync(id, ct);

        course.CertificateEnabled = r.CertificateEnabled;
        course.ReviewRequiredForCertificate = r.ReviewRequiredForCertificate;
        course.UpdatedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<CourseStudentDto>> GetStudentsAsync(int id, CancellationToken ct = default)
    {
        await EnsureOwnerAsync(id, ct);

        return await _db.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == id)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new CourseStudentDto
            {
                StudentId = e.StudentId,
                FullName = e.Student.FullName,
                UserName = e.Student.UserName,
                EnrolledAt = e.EnrolledAt,
                ProgressPercent = e.ProgressPercent,
                CompletedAt = e.CompletedAt,
                CertificateStatus = e.Certificate != null
                    ? (CertificateStatus?)e.Certificate.Status
                    : null
            })
            .ToListAsync(ct);
    }

    // ---------- Helpers ----------

    private async Task<Course> GetOwnedAsync(int id, CancellationToken ct)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        if (course.TeacherId != _current.UserId) throw new ForbiddenException();
        return course;
    }

    private async Task EnsureOwnerAsync(int id, CancellationToken ct)
    {
        var ownerId = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => (int?)c.TeacherId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        if (ownerId != _current.UserId) throw new ForbiddenException();
    }

    private async Task<Level> GetActiveLevelAsync(int levelId, CancellationToken ct)
    {
        var level = await _db.Levels.FirstOrDefaultAsync(l => l.Id == levelId, ct);
        if (level == null || !level.IsActive)
            throw new ValidationFailedException("levelId", "المستوى غير موجود أو غير نشط");
        return level;
    }

    private static string? NullIfEmpty(string? s)
        => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}