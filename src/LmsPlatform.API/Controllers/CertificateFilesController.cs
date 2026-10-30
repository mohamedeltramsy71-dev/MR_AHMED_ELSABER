using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Authorize(Policy = "StudentOnly")]
public class CertificateFilesController : ControllerBase
{
    private readonly ICertificateDownloadService _download;

    public CertificateFilesController(ICertificateDownloadService download) => _download = download;

    [HttpGet("api/student/certificates/{id:int}/download")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var f = await _download.DownloadPdfAsync(id, ct);

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return File(f.Stream, f.ContentType, f.FileName);
    }
}