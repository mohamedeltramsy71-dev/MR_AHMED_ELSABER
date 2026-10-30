using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Certificates;

namespace LmsPlatform.Application.Interfaces;

public interface ICertificateService
{
    /// ينشئ الشهادة لو الكورس منتهٍ والشهادة مفعّلة ولا توجد شهادة. يرجّع true لو أُنشئت الآن
    Task<bool> IssueIfEligibleAsync(int enrollmentId, CancellationToken ct = default);

    Task<IReadOnlyList<CertificateDto>> GetMineAsync(CancellationToken ct = default);
    Task<CertificateDto> ClaimAsync(int id, CancellationToken ct = default);
    Task<PagedResult<TeacherCertificateDto>> SearchForTeacherAsync(CertificateFilter filter, CancellationToken ct = default);
    Task<VerifyCertificateDto> VerifyAsync(string number, CancellationToken ct = default);

    // DownloadPdfAsync يُضاف مع مولّد الـ PDF (الدفعة التالية)
}