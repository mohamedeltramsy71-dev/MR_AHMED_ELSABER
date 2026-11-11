using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Levels;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class LevelService : ILevelService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;

    public LevelService(IAppDbContext db, ICurrentUser current)
    {
        _db = db;
        _current = current;
    }

    public async Task<IReadOnlyList<LevelDto>> GetAllAsync(bool includeInactive, CancellationToken ct = default)
    {
        var query = _db.Levels.AsNoTracking();

        // غير المدرس يرى المستويات النشطة فقط
        if (!(includeInactive && _current.IsTeacher))
            query = query.Where(l => l.IsActive);

        return await query
            .OrderBy(l => l.SortOrder).ThenBy(l => l.Id)
            .Select(l => new LevelDto
            {
                Id = l.Id,
                Name = l.Name,
                SortOrder = l.SortOrder,
                IsActive = l.IsActive,
                StudentsCount = l.Students.Count,
                CoursesCount = l.Courses.Count
            })
            .ToListAsync(ct);
    }

    public async Task<LevelDto> CreateAsync(UpsertLevelRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        await EnsureNameUniqueAsync(name, null, ct);

        var level = new Level { Name = name, SortOrder = request.SortOrder, IsActive = request.IsActive };
        _db.Levels.Add(level);
        await _db.SaveChangesAsync(ct);

        return ToDto(level, 0, 0);
    }

    public async Task<LevelDto> UpdateAsync(int id, UpsertLevelRequest request, CancellationToken ct = default)
    {
        var level = await _db.Levels.FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new NotFoundException("المستوى غير موجود");

        var name = request.Name.Trim();
        await EnsureNameUniqueAsync(name, id, ct);

        level.Name = name;
        level.SortOrder = request.SortOrder;
        level.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);

        var students = await _db.Users.CountAsync(u => u.LevelId == id, ct);
        var courses = await _db.Courses.CountAsync(c => c.LevelId == id, ct);
        return ToDto(level, students, courses);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var level = await _db.Levels.FirstOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new NotFoundException("المستوى غير موجود");

        // نفحص المحذوفين soft أيضًا لأن الـ FK يمنع الحذف الفعلي
        var inUse = await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.LevelId == id, ct)
                    || await _db.Courses.IgnoreQueryFilters().AnyAsync(c => c.LevelId == id, ct);

        if (inUse)
            throw new ConflictException(ErrorCodes.LevelInUse,
                "المستوى مرتبط بطلاب أو كورسات، عطّله بدلًا من حذفه");

        _db.Levels.Remove(level);
        await _db.SaveChangesAsync(ct);
    }

    private async Task EnsureNameUniqueAsync(string name, int? excludeId, CancellationToken ct)
    {
        var exists = await _db.Levels.AnyAsync(l => l.Name == name && (excludeId == null || l.Id != excludeId), ct);
        if (exists)
            throw new ValidationFailedException("name", "اسم المستوى مستخدم بالفعل");
    }

    private static LevelDto ToDto(Level l, int students, int courses) => new()
    {
        Id = l.Id,
        Name = l.Name,
        SortOrder = l.SortOrder,
        IsActive = l.IsActive,
        StudentsCount = students,
        CoursesCount = courses
    };
}