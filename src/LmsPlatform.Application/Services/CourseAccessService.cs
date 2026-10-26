using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class CourseAccessService : ICourseAccessService
{
    private const int MaxGenerateTries = 10;

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;

    public CourseAccessService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock)
    {
        _db = db;
        _current = current;
        _clock = clock;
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
}