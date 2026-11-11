using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Certificates;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Application.Services;

public class CertificateDownloadService : ICertificateDownloadService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly ICertificatePdfGenerator _pdf;
    private readonly AppOptions _app;

    public CertificateDownloadService(IAppDbContext db, ICurrentUser current,
        ICertificatePdfGenerator pdf, IOptions<AppOptions> app)
    {
        _db = db;
        _current = current;
        _pdf = pdf;
        _app = app.Value;
    }

    public async Task<DownloadedFile> DownloadPdfAsync(int certificateId, CancellationToken ct = default)
    {
        var c = await _db.Certificates.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == certificateId)
            .Select(x => new
            {
                x.StudentId,
                x.Status,
                x.CertificateNumber,
                x.IssuedAt,
                StudentName = x.Student.FullName,
                CourseTitle = x.Course.Title,
                TeacherName = x.Course.Teacher.FullName
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("الشهادة غير موجودة");

        // الطالب لا يحمّل شهادة غيره
        if (c.StudentId != _current.UserId) throw new ForbiddenException();

        if (c.Status != CertificateStatus.Claimed)
            throw new ConflictException(ErrorCodes.CertNotAvailable, "استلم الشهادة أولًا ثم حمّلها");

        var baseUrl = (_app.PublicBaseUrl ?? string.Empty).TrimEnd('/');

        var bytes = _pdf.Generate(new CertificateData(
            _app.PlatformName,
            c.StudentName,
            c.CourseTitle,
            c.TeacherName,
            c.CertificateNumber,
            c.IssuedAt,
            $"{baseUrl}/verify/{c.CertificateNumber}"));

        return new DownloadedFile(new MemoryStream(bytes), "application/pdf", $"certificate-{c.CertificateNumber}.pdf");
    }
}