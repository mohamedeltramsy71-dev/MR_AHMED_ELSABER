using LmsPlatform.Application.Common;

namespace LmsPlatform.Application.Interfaces;

public interface ICertificateDownloadService
{
    /// الشهادة المستلَمة فقط، وللطالب صاحبها فقط
    Task<DownloadedFile> DownloadPdfAsync(int certificateId, CancellationToken ct = default);
}