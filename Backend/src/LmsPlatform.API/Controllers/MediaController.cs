using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
public class MediaController : ControllerBase
{
    private const long ThumbnailRequestLimit = 3L * 1024 * 1024;
    private const long PdfRequestLimit = 22L * 1024 * 1024;

    private readonly ICourseMediaService _media;

    public MediaController(ICourseMediaService media) => _media = media;

    [HttpPost("api/courses/{id:int}/thumbnail")]
    [Authorize(Policy = "TeacherOnly")]
    [RequestSizeLimit(ThumbnailRequestLimit)]
    public async Task<IActionResult> SetThumbnail(int id, IFormFile? file, CancellationToken ct)
    {
        EnsureFile(file);
        await using var stream = file!.OpenReadStream();
        var url = await _media.SetThumbnailAsync(id, stream, file.FileName, file.ContentType, ct);
        return Ok(new { thumbnailUrl = url });
    }

    [HttpPost("api/lessons/{id:int}/file")]
    [Authorize(Policy = "TeacherOnly")]
    [RequestSizeLimit(PdfRequestLimit)]
    public async Task<IActionResult> UploadLessonFile(int id, IFormFile? file, CancellationToken ct)
    {
        EnsureFile(file);
        await using var stream = file!.OpenReadStream();
        await _media.UploadLessonFileAsync(id, stream, file.FileName, file.ContentType, ct);
        return NoContent();
    }

    [HttpGet("api/lessons/{id:int}/file")]
    [Authorize(Policy = "TeacherOnly")]
    public Task<IActionResult> TeacherFile(int id, CancellationToken ct) => Download(id, false, ct);

    [HttpGet("api/student/lessons/{id:int}/file")]
    [Authorize(Policy = "StudentOnly")]
    public Task<IActionResult> StudentFile(int id, CancellationToken ct) => Download(id, true, ct);

    private async Task<IActionResult> Download(int id, bool forStudent, CancellationToken ct)
    {
        var f = await _media.GetLessonFileAsync(id, forStudent, ct);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return File(f.Stream, f.ContentType, enableRangeProcessing: true);
    }

    private static void EnsureFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ValidationFailedException("file", "الملف مطلوب");
    }
}