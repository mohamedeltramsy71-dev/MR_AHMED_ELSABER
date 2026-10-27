using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class CourseMediaService : ICourseMediaService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IFileStorage _storage;
    private readonly IDateTimeProvider _clock;

    public CourseMediaService(IAppDbContext db, ICurrentUser current,
        IFileStorage storage, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _storage = storage;
        _clock = clock;
    }

    public async Task<string> SetThumbnailAsync(int courseId, Stream file, string fileName,
        string? contentType, CancellationToken ct = default)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == courseId, ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        if (course.TeacherId != _current.UserId) throw new ForbiddenException();

        var stored = await _storage.SaveAsync(file, FileKind.CourseThumbnail, fileName, contentType, ct);
        var old = course.ThumbnailUrl;

        course.ThumbnailUrl = stored.Path;
        course.UpdatedAt = _clock.UtcNow;

        try { await _db.SaveChangesAsync(ct); }
        catch
        {
            await _storage.DeleteAsync(stored.Path, CancellationToken.None);
            throw;
        }

        if (!string.IsNullOrEmpty(old)) await _storage.DeleteAsync(old, ct);
        return stored.Path;
    }

    public async Task UploadLessonFileAsync(int lessonId, Stream file, string fileName,
        string? contentType, CancellationToken ct = default)
    {
        var lesson = await _db.Lessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, ct)
            ?? throw new NotFoundException("الدرس غير موجود");

        if (lesson.Section.Course.TeacherId != _current.UserId) throw new ForbiddenException();

        if (lesson.LessonType != LessonType.Pdf)
            throw new ValidationFailedException("lessonType", "رفع الملف متاح لدروس PDF فقط");

        var stored = await _storage.SaveAsync(file, FileKind.LessonPdf, fileName, contentType, ct);
        var old = lesson.ContentUrl;

        lesson.ContentUrl = stored.Path;

        try { await _db.SaveChangesAsync(ct); }
        catch
        {
            await _storage.DeleteAsync(stored.Path, CancellationToken.None);
            throw;
        }

        if (!string.IsNullOrEmpty(old)) await _storage.DeleteAsync(old, ct);
    }

    public async Task<DownloadedFile> GetLessonFileAsync(int lessonId, bool forStudent, CancellationToken ct = default)
    {
        var lesson = await _db.Lessons.AsNoTracking()
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, ct)
            ?? throw new NotFoundException("الدرس غير موجود");

        var course = lesson.Section.Course;

        if (forStudent)
        {
            // غير المنشور لا يظهر للطلاب مطلقًا
            if (!course.IsPublished) throw new NotFoundException("الدرس غير موجود");

            var enrolled = await _db.Enrollments.AnyAsync(
                e => e.StudentId == _current.UserId && e.CourseId == course.Id, ct);

            if (!enrolled)
                throw new ForbiddenException(ErrorCodes.NotEnrolled, "يجب الانضمام للكورس أولًا");
        }
        else if (course.TeacherId != _current.UserId)
        {
            throw new ForbiddenException();
        }

        if (lesson.LessonType != LessonType.Pdf || string.IsNullOrEmpty(lesson.ContentUrl))
            throw new NotFoundException("لا يوجد ملف لهذا الدرس");

        var stream = await _storage.OpenReadAsync(lesson.ContentUrl, ct);
        return new DownloadedFile(stream, "application/pdf", $"lesson-{lesson.Id}.pdf");
    }
}