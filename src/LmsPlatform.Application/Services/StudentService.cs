using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.DTOs.Students;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LmsPlatform.Application.Services;

public class StudentService : IStudentService
{
    private static readonly PasswordHasher<User> Hasher = new();

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly IEmailQueue _emailQueue;
    private readonly IEmailTemplateRenderer _templates;
    private readonly ILogger<StudentService> _logger;

    public StudentService(
        IAppDbContext db,
        ICurrentUser current,
        IDateTimeProvider clock,
        IEmailQueue emailQueue,
        IEmailTemplateRenderer templates,
        ILogger<StudentService> logger)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _emailQueue = emailQueue;
        _templates = templates;
        _logger = logger;
    }

    public async Task<PagedResult<StudentListItemDto>> SearchAsync(StudentFilter f, CancellationToken ct = default)
    {
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 100);

        var q = _db.Users.AsNoTracking().Where(u => u.Role == UserRole.Student);

        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(u => u.FullName.Contains(s) || u.UserName.Contains(s) || u.Email.Contains(s));
        }
        if (f.LevelId.HasValue) q = q.Where(u => u.LevelId == f.LevelId);
        if (f.IsActive.HasValue) q = q.Where(u => u.IsActive == f.IsActive);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(u => u.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new StudentListItemDto
            {
                Id = u.Id,
                FullName = u.FullName,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.Phone,
                LevelId = u.LevelId,
                LevelName = u.Level == null ? null : u.Level.Name,
                IsActive = u.IsActive,
                EnrollmentsCount = u.Enrollments.Count,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync(ct);

        return new PagedResult<StudentListItemDto>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<StudentListItemDto> CreateAsync(CreateStudentRequest r, CancellationToken ct = default)
    {
        var userName = r.UserName.Trim().ToLowerInvariant();

        // نفحص المحذوفين soft أيضًا لأن الفهرس الفريد يشملهم
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.UserName == userName, ct))
            throw new ConflictException(ErrorCodes.UsernameTaken, "اسم المستخدم مستخدم بالفعل");

        var level = await GetActiveLevelAsync(r.LevelId, ct);

        var student = new User
        {
            FullName = r.FullName.Trim(),
            UserName = userName,
            Email = r.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim(),
            Role = UserRole.Student,
            LevelId = level.Id,
            IsActive = true,
            MustChangePassword = true,
            CreatedByUserId = _current.UserId
        };
        student.PasswordHash = Hasher.HashPassword(student, r.Password);

        _db.Users.Add(student);
        await _db.SaveChangesAsync(ct);

        if (r.SendWelcomeEmail)
            await TryQueueWelcomeEmailAsync(student, ct);

        return ToListItem(student, level.Name);
    }

    public async Task<StudentDetailsDto> GetDetailsAsync(int id, CancellationToken ct = default)
    {
        var dto = await _db.Users.AsNoTracking()
            .Where(u => u.Id == id && u.Role == UserRole.Student)
            .Select(u => new StudentDetailsDto
            {
                Id = u.Id,
                FullName = u.FullName,
                UserName = u.UserName,
                Email = u.Email,
                Phone = u.Phone,
                AvatarUrl = u.AvatarUrl,
                LevelId = u.LevelId,
                LevelName = u.Level == null ? null : u.Level.Name,
                IsActive = u.IsActive,
                MustChangePassword = u.MustChangePassword,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الطالب غير موجود");

        dto.Courses = await _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == id)
            .OrderByDescending(e => e.EnrolledAt)
            .Select(e => new StudentCourseProgressDto
            {
                CourseId = e.CourseId,
                CourseTitle = e.Course.Title,
                ProgressPercent = e.ProgressPercent,
                EnrolledAt = e.EnrolledAt,
                CompletedAt = e.CompletedAt
            })
            .ToListAsync(ct);

        dto.QuizResults = await _db.QuizAttempts.AsNoTracking()
            .Where(a => a.StudentId == id && a.SubmittedAt != null)
            .OrderByDescending(a => a.SubmittedAt)
            .Take(50)
            .Select(a => new StudentQuizResultDto
            {
                AttemptId = a.Id,
                QuizTitle = a.Quiz.Title,
                CourseTitle = a.Quiz.Course.Title,
                AttemptNumber = a.AttemptNumber,
                Percent = a.Percent,
                IsPassed = a.IsPassed,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync(ct);

        dto.Certificates = await _db.Certificates.AsNoTracking()
            .Where(c => c.StudentId == id)
            .OrderByDescending(c => c.IssuedAt)
            .Select(c => new StudentCertificateDto
            {
                Id = c.Id,
                CourseTitle = c.Course.Title,
                CertificateNumber = c.CertificateNumber,
                Status = c.Status,
                IssuedAt = c.IssuedAt,
                ClaimedAt = c.ClaimedAt
            })
            .ToListAsync(ct);

        return dto;
    }

    public async Task<StudentListItemDto> UpdateAsync(int id, UpdateStudentRequest r, CancellationToken ct = default)
    {
        var student = await GetStudentAsync(id, ct);

        student.FullName = r.FullName.Trim();
        student.Email = r.Email.Trim();
        student.Phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        await _db.SaveChangesAsync(ct);

        var levelName = student.LevelId == null ? null
            : await _db.Levels.Where(l => l.Id == student.LevelId).Select(l => l.Name).FirstOrDefaultAsync(ct);

        return ToListItem(student, levelName);
    }

    public async Task ChangeLevelAsync(int id, int levelId, CancellationToken ct = default)
    {
        var student = await GetStudentAsync(id, ct);
        var level = await GetActiveLevelAsync(levelId, ct);

        student.LevelId = level.Id;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetStatusAsync(int id, bool isActive, CancellationToken ct = default)
    {
        var student = await GetStudentAsync(id, ct);
        student.IsActive = isActive;

        if (!isActive) await RevokeAllTokensAsync(id, ct);

        await _db.SaveChangesAsync(ct);
    }

    public async Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct = default)
    {
        var student = await GetStudentAsync(id, ct);

        student.PasswordHash = Hasher.HashPassword(student, newPassword);
        student.MustChangePassword = true;

        await RevokeAllTokensAsync(id, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SoftDeleteAsync(int id, CancellationToken ct = default)
    {
        var student = await GetStudentAsync(id, ct);
        student.IsDeleted = true;
        student.IsActive = false;

        await RevokeAllTokensAsync(id, ct);
        await _db.SaveChangesAsync(ct);
    }

    // ---------- Helpers ----------

    // إيميل الترحيب بدون كلمة المرور، بالتخطيط الموحّد وزر "تسجيل الدخول"
    private async Task TryQueueWelcomeEmailAsync(User student, CancellationToken ct)
    {
        try
        {
            const string title = "مرحبًا بك في المنصة";

            var body =
                $"مرحبًا {student.FullName}،\n" +
                "تم إنشاء حسابك على المنصة بنجاح.\n" +
                $"اسم المستخدم: {student.UserName}\n" +
                "سيتم تزويدك بكلمة المرور من الإدارة، وستُطلب منك تغييرها عند أول تسجيل دخول.";

            var rendered = _templates.Render("WelcomeStudent", new EmailModel(title, body, "/login"));
            await _emailQueue.EnqueueAsync(student.Email, rendered.Subject, rendered.Html, null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // فشل الإيميل لا يجب أن يلغي إنشاء الحساب
            _logger.LogError(ex, "Failed to queue welcome email for student {StudentId}", student.Id);
        }
    }

    private async Task<User> GetStudentAsync(int id, CancellationToken ct)
        => await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Student, ct)
           ?? throw new NotFoundException("الطالب غير موجود");

    private async Task<Level> GetActiveLevelAsync(int levelId, CancellationToken ct)
    {
        var level = await _db.Levels.FirstOrDefaultAsync(l => l.Id == levelId, ct);
        if (level == null || !level.IsActive)
            throw new ValidationFailedException("levelId", "المستوى غير موجود أو غير نشط");
        return level;
    }

    private async Task RevokeAllTokensAsync(int userId, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var t in tokens) t.RevokedAt = now;
    }

    private static StudentListItemDto ToListItem(User u, string? levelName) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        UserName = u.UserName,
        Email = u.Email,
        Phone = u.Phone,
        LevelId = u.LevelId,
        LevelName = levelName,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt,
        LastLoginAt = u.LastLoginAt
    };
}