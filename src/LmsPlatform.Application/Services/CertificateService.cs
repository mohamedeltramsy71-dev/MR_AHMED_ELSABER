using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Certificates;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Services;

public class CertificateService : ICertificateService
{
    private const int MaxNumberTries = 10;

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly INotificationService _notifications;

    public CertificateService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock,
        INotificationService notifications)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _notifications = notifications;
    }

    public async Task<bool> IssueIfEligibleAsync(int enrollmentId, CancellationToken ct = default)
    {
        var e = await _db.Enrollments.AsNoTracking()
            .Where(x => x.Id == enrollmentId)
            .Select(x => new
            {
                x.Id,
                x.StudentId,
                x.CourseId,
                Completed = x.CompletedAt != null,
                Enabled = x.Course.CertificateEnabled,
                CourseTitle = x.Course.Title
            })
            .FirstOrDefaultAsync(ct);

        if (e is null || !e.Completed || !e.Enabled) return false;

        if (await _db.Certificates.AnyAsync(c => c.EnrollmentId == enrollmentId, ct)) return false;

        var now = _clock.UtcNow;
        var cert = new Certificate
        {
            EnrollmentId = e.Id,
            StudentId = e.StudentId,
            CourseId = e.CourseId,
            CertificateNumber = await GenerateUniqueNumberAsync(now.Year, ct),
            Status = CertificateStatus.Available,
            IssuedAt = now
        };

        _db.Certificates.Add(cert);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // سباق: طلب آخر أنشأ الشهادة (الفهرس الفريد على EnrollmentId)
            _db.Certificates.Remove(cert); // يفصله عن الـ Tracker
            return false;
        }

        // إشعار الطالب بأن الشهادة أصبحت متاحة (موقع فقط، الإيميل اختياري ومُعطّل)
        var (title, body) = NotificationTexts.CertificateAvailable(e.CourseTitle);
        await _notifications.NotifyAsync(e.StudentId, NotificationType.CertificateAvailable, title, body,
            relatedEntityType: "Certificate", relatedEntityId: cert.Id,
            actionUrl: "/student/certificates",
            sendEmail: false, emailTemplate: "CertificateAvailable", ct: ct);

        return true;
    }

    public async Task<IReadOnlyList<CertificateDto>> GetMineAsync(CancellationToken ct = default)
        => await QueryMine(_current.UserId).OrderByDescending(c => c.IssuedAt).ToListAsync(ct);

    public async Task<CertificateDto> ClaimAsync(int id, CancellationToken ct = default)
    {
        var sid = _current.UserId;

        var cert = await _db.Certificates.IgnoreQueryFilters()
            .Include(c => c.Course)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("الشهادة غير موجودة");

        // الطالب لا يستلم شهادة غيره
        if (cert.StudentId != sid) throw new ForbiddenException();

        // الاستلام مرة ثانية آمن: نرجّع الشهادة كما هي (بدون إشعار مكرر)
        if (cert.Status == CertificateStatus.Claimed)
            return await QueryMine(sid).FirstAsync(c => c.Id == id, ct);

        if (cert.Course.ReviewRequiredForCertificate)
        {
            var reviewed = await _db.CourseReviews.AnyAsync(r => r.EnrollmentId == cert.EnrollmentId, ct);
            if (!reviewed)
                throw new ConflictException(ErrorCodes.ReviewRequired, "قيّم الكورس أولًا قبل استلام الشهادة");
        }

        cert.Status = CertificateStatus.Claimed;
        cert.ClaimedAt = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);

        // إشعار المدرس (موقع + إيميل) بأن الطالب استلم الشهادة
        var studentName = await _db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.Id == cert.StudentId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct) ?? "طالب";

        var (title, body) = NotificationTexts.CertificateClaimed(studentName, cert.Course.Title, cert.CertificateNumber);
        await _notifications.NotifyAsync(cert.Course.TeacherId, NotificationType.CertificateClaimed, title, body,
            relatedEntityType: "Certificate", relatedEntityId: cert.Id,
            actionUrl: "/teacher/certificates",
            sendEmail: true, emailTemplate: "CertificateClaimed", ct: ct);

        return await QueryMine(sid).FirstAsync(c => c.Id == id, ct);
    }

    public async Task<PagedResult<TeacherCertificateDto>> SearchForTeacherAsync(CertificateFilter f, CancellationToken ct = default)
    {
        var page = Math.Max(1, f.Page);
        var pageSize = Math.Clamp(f.PageSize, 1, 100);
        var tid = _current.UserId;

        // الطالب أو الكورس المحذوف حذفًا ناعمًا يظل ظاهرًا في سجل الشهادات
        var q = _db.Certificates.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Course.TeacherId == tid);

        if (f.CourseId.HasValue) q = q.Where(c => c.CourseId == f.CourseId);
        if (f.StudentId.HasValue) q = q.Where(c => c.StudentId == f.StudentId);
        if (f.Status.HasValue) q = q.Where(c => c.Status == f.Status);
        if (f.From.HasValue) q = q.Where(c => c.IssuedAt >= f.From.Value.Date);
        if (f.To.HasValue) q = q.Where(c => c.IssuedAt < f.To.Value.Date.AddDays(1));

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(c => c.IssuedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new TeacherCertificateDto
            {
                Id = c.Id,
                StudentId = c.StudentId,
                StudentName = c.Student.FullName,
                CourseId = c.CourseId,
                CourseTitle = c.Course.Title,
                CertificateNumber = c.CertificateNumber,
                Status = c.Status,
                IssuedAt = c.IssuedAt,
                ClaimedAt = c.ClaimedAt
            })
            .ToListAsync(ct);

        return new PagedResult<TeacherCertificateDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<VerifyCertificateDto> VerifyAsync(string number, CancellationToken ct = default)
    {
        var n = CertificateNumber.Normalize(number);
        if (!CertificateNumber.IsValidFormat(n)) throw new NotFoundException("الشهادة غير موجودة");

        // الشهادة المستلَمة فقط هي الشهادة الفعلية
        return await _db.Certificates.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.CertificateNumber == n && c.Status == CertificateStatus.Claimed)
            .Select(c => new VerifyCertificateDto
            {
                CertificateNumber = c.CertificateNumber,
                StudentName = c.Student.FullName,
                CourseTitle = c.Course.Title,
                IssuedAt = c.IssuedAt,
                ClaimedAt = c.ClaimedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الشهادة غير موجودة");
    }

    // ---------- Helpers ----------

    private IQueryable<CertificateDto> QueryMine(int studentId)
        => _db.Certificates.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.StudentId == studentId)
            .Select(c => new CertificateDto
            {
                Id = c.Id,
                CourseId = c.CourseId,
                CourseTitle = c.Course.Title,
                CertificateNumber = c.CertificateNumber,
                Status = c.Status,
                IssuedAt = c.IssuedAt,
                ClaimedAt = c.ClaimedAt,
                NeedsReview = c.Course.ReviewRequiredForCertificate
                              && !_db.CourseReviews.Any(r => r.EnrollmentId == c.EnrollmentId),
                CanClaim = c.Status == CertificateStatus.Available
                           && !(c.Course.ReviewRequiredForCertificate
                                && !_db.CourseReviews.Any(r => r.EnrollmentId == c.EnrollmentId))
            });

    private async Task<string> GenerateUniqueNumberAsync(int year, CancellationToken ct)
    {
        for (var i = 0; i < MaxNumberTries; i++)
        {
            var number = CertificateNumber.Generate(year);
            if (!await _db.Certificates.AnyAsync(c => c.CertificateNumber == number, ct))
                return number;
        }

        throw new InvalidOperationException("تعذّر توليد رقم شهادة فريد");
    }
}