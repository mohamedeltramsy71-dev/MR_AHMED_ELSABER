using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class LessonService : ILessonService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;

    public LessonService(IAppDbContext db, ICurrentUser current)
    {
        _db = db;
        _current = current;
    }

    public async Task<LessonDto> CreateAsync(int sectionId, UpsertLessonRequest r, CancellationToken ct = default)
    {
        var section = await _db.Sections.Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == sectionId, ct)
            ?? throw new NotFoundException("القسم غير موجود");

        if (section.Course.TeacherId != _current.UserId) throw new ForbiddenException();

        var max = await _db.Lessons.Where(l => l.SectionId == sectionId)
            .MaxAsync(l => (int?)l.SortOrder, ct) ?? 0;

        var lesson = new Lesson { SectionId = sectionId, SortOrder = max + 1 };
        Apply(lesson, r);

        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync(ct);

        return ToDto(lesson);
    }

    public async Task<LessonDto> UpdateAsync(int id, UpsertLessonRequest r, CancellationToken ct = default)
    {
        var lesson = await GetOwnedAsync(id, ct);

        Apply(lesson, r);
        await _db.SaveChangesAsync(ct);

        return ToDto(lesson);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var lesson = await GetOwnedAsync(id, ct);
        var courseId = lesson.Section.CourseId;

        // TODO (دفعة 4): حذف ملف الـ PDF من التخزين لو الدرس من نوع Pdf
        _db.Lessons.Remove(lesson); // يحذف LessonProgress بالـ Cascade
        await _db.SaveChangesAsync(ct);

        await CourseProgressCalculator.RecalculateCourseAsync(_db, courseId, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReorderAsync(int sectionId, IReadOnlyList<ReorderItem> items, CancellationToken ct = default)
    {
        var section = await _db.Sections.Include(s => s.Course).AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sectionId, ct)
            ?? throw new NotFoundException("القسم غير موجود");

        if (section.Course.TeacherId != _current.UserId) throw new ForbiddenException();

        ReorderRules.Validate(items);

        var lessons = await _db.Lessons.Where(l => l.SectionId == sectionId).ToDictionaryAsync(l => l.Id, ct);

        foreach (var item in items)
        {
            if (!lessons.TryGetValue(item.Id, out var lesson))
                throw new ValidationFailedException("items", "يوجد درس لا يتبع هذا القسم");
            lesson.SortOrder = item.SortOrder;
        }

        await _db.SaveChangesAsync(ct);
    }

    // ---------- Helpers ----------

    private async Task<Lesson> GetOwnedAsync(int id, CancellationToken ct)
    {
        var lesson = await _db.Lessons
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new NotFoundException("الدرس غير موجود");

        if (lesson.Section.Course.TeacherId != _current.UserId) throw new ForbiddenException();
        return lesson;
    }

    private static void Apply(Lesson lesson, UpsertLessonRequest r)
    {
        var previousType = lesson.LessonType;

        lesson.Title = r.Title.Trim();
        lesson.LessonType = r.LessonType;
        lesson.DurationSeconds = r.DurationSeconds;

        switch (r.LessonType)
        {
            case LessonType.Video:
                lesson.ContentUrl = r.ContentUrl!.Trim();
                lesson.TextContent = null;
                break;

            case LessonType.Text:
                lesson.TextContent = HtmlText.Sanitize(r.TextContent!);
                lesson.ContentUrl = null;
                break;

            case LessonType.Pdf:
                // مسار الملف يُحدَّد بالرفع فقط؛ عند التحويل من نوع آخر نفرّغ القيم القديمة
                if (previousType != LessonType.Pdf) lesson.ContentUrl = null;
                lesson.TextContent = null;
                break;
        }
    }

    private static LessonDto ToDto(Lesson l) => new()
    {
        Id = l.Id,
        Title = l.Title,
        LessonType = l.LessonType,
        // مسار PDF الخاص لا يُكشف؛ نعرض رابط الـ Endpoint بدله
        ContentUrl = l.LessonType == LessonType.Pdf
            ? (l.ContentUrl == null ? null : $"/api/lessons/{l.Id}/file")
            : l.ContentUrl,
        TextContent = l.TextContent,
        DurationSeconds = l.DurationSeconds,
        SortOrder = l.SortOrder
    };
}