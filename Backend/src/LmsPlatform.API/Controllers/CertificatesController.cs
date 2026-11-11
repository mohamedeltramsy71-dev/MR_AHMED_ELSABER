using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Certificates;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
public class CertificatesController : ControllerBase
{
    private readonly ICertificateService _certificates;

    public CertificatesController(ICertificateService certificates) => _certificates = certificates;

    [HttpGet("api/student/certificates")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<IReadOnlyList<CertificateDto>>> Mine(CancellationToken ct)
        => Ok(await _certificates.GetMineAsync(ct));

    [HttpPost("api/student/certificates/{id:int}/claim")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<CertificateDto>> Claim(int id, CancellationToken ct)
        => Ok(await _certificates.ClaimAsync(id, ct));

    [HttpGet("api/teacher/certificates")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<PagedResult<TeacherCertificateDto>>> TeacherList(
        [FromQuery] CertificateFilter filter, CancellationToken ct)
        => Ok(await _certificates.SearchForTeacherAsync(filter, ct));

    // عام: بدون تسجيل دخول (صفحة التحقق من QR)
    [HttpGet("api/certificates/verify/{number}")]
    [AllowAnonymous]
    public async Task<ActionResult<VerifyCertificateDto>> Verify(string number, CancellationToken ct)
        => Ok(await _certificates.VerifyAsync(number, ct));
}