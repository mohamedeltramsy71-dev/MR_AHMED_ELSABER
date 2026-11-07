using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LmsPlatform.Application.Services;

public class SectionService : ISectionService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IFileStorage _storage;
    private readonly ILogger<SectionService> _logger;

    public SectionService(IAppDbContext db, ICurrentUser current, IFileStorage storage,
        ILogger<SectionService> logger)
    {
        _db = db;
        _current = current;
        _storage = storage;
        _logger = logger;
    }

    public async Task<SectionDto> CreateAsync(int courseId, UpsertSectionRequest r, CancellationToken ct = default)
    {
        await EnsureCourseOwnerAsync(courseId, ct);

        var max = await _db.Sections.Where(s => s.CourseId == courseId)
            .MaxAsync(s => (int?)s.SortOrder, ct) ?? 0;

        var section = new Section { CourseId = courseId, Title = r.Title.Trim(), SortOrder = max + 1 };
        _db.Sections.Add(section);
        await _db.SaveChangesAsync(ct);

        return ToDto(section);
    }

    public async Task<SectionDto> UpdateAsync(int id, UpsertSectionRequest r, CancellationToken ct = default)
    {
        var section = await GetOwnedAsync(id, ct);

        section.Title = r.Title.Trim();
        await _db.SaveChangesAsync(ct);

        return ToDto(section);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var section = await GetOwnedAsync(id, ct);

        // ملفات PDF لدروس القسم (تُحذف من القرص بعد نجاح الحفظ)
        var pdfPaths = await _db.Lessons
            .Where(l => l.SectionId == id && l.LessonType == LessonType.Pdf && l.ContentUrl != null)
            .Select(l => l.ContentUrl!)
            .ToListAsync(ct);

        // الـ FK على Quizzes.SectionId بدون Cascade: نصفّرها أولًا فتصبح كويزات عامة للكورس
        var quizzes = await _db.Quizzes.Where(q => q.SectionId == id).ToListAsync(ct);
        foreach (var q in quizzes) q.SectionId = null;

        _db.Sections.Remove(section); // يحذف الدروس وتقدّمها بالـ Cascade
        await _db.SaveChangesAsync(ct);

        await CourseProgressCalculator.RecalculateCourseAsync(_db, section.CourseId, ct);
        await _db.SaveChangesAsync(ct);

        foreach (var path in pdfPaths)
        {
            try
            {
                await _storage.DeleteAsync(path, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete lesson file {Path}", path);
            }
        }
    }

    public async Task ReorderAsync(int courseId, IReadOnlyList<ReorderItem> items, CancellationToken ct = default)
    {
        await EnsureCourseOwnerAsync(courseId, ct);
        ReorderRules.Validate(items);

        var sections = await _db.Sections.Where(s => s.CourseId == courseId).ToDictionaryAsync(s => s.Id, ct);

        foreach (var item in items)
        {
            if (!sections.TryGetValue(item.Id, out var section))
                throw new ValidationFailedException("items", "يوجد قسم لا يتبع هذا الكورس");
            section.SortOrder = item.SortOrder;
        }

        await _db.SaveChangesAsync(ct);
    }

    // ---------- Helpers ----------

    private async Task EnsureCourseOwnerAsync(int courseId, CancellationToken ct)
    {
        var ownerId = await _db.Courses.AsNoTracking()
            .Where(c => c.Id == courseId)
            .Select(c => (int?)c.TeacherId)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الكورس غير موجود");

        if (ownerId != _current.UserId) throw new ForbiddenException();
    }

    private async Task<Section> GetOwnedAsync(int id, CancellationToken ct)
    {
        var section = await _db.Sections.Include(s => s.Course)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new NotFoundException("القسم غير موجود");

        if (section.Course.TeacherId != _current.UserId) throw new ForbiddenException();
        return section;
    }

    private static SectionDto ToDto(Section s) => new()
    {
        Id = s.Id,
        Title = s.Title,
        SortOrder = s.SortOrder
    };
}