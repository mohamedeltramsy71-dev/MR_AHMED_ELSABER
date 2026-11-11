using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Notes;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
public class NotesController : ControllerBase
{
    private readonly INoteService _notes;

    public NotesController(INoteService notes) => _notes = notes;

    // ---------- الطالب ----------

    [HttpPost("api/student/notes")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<NoteRequestDto>> RequestNote(CreateNoteRequest request, CancellationToken ct)
    {
        var dto = await _notes.RequestAsync(request, ct);
        return Created($"/api/student/notes", dto);
    }

    [HttpGet("api/student/notes")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<IReadOnlyList<NoteRequestDto>>> Mine(CancellationToken ct)
        => Ok(await _notes.GetMineAsync(ct));

    [HttpGet("api/student/notes/files/{fileId:int}")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> DownloadFile(int fileId, CancellationToken ct)
    {
        var f = await _notes.GetFileAsync(fileId, ct);

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return File(f.Stream, f.ContentType, f.FileName, enableRangeProcessing: true);
    }

    // ---------- المدرس ----------

    [HttpGet("api/teacher/notes")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<PagedResult<TeacherNoteDto>>> List([FromQuery] NoteFilter filter, CancellationToken ct)
        => Ok(await _notes.SearchAsync(filter, ct));

    [HttpGet("api/teacher/notes/{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<TeacherNoteDetailsDto>> Get(int id, CancellationToken ct)
        => Ok(await _notes.GetAsync(id, ct));

    // multipart/form-data: files[] + reply?
    [HttpPost("api/teacher/notes/{id:int}/deliver")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<TeacherNoteDetailsDto>> Deliver(
        int id, [FromForm] DeliverNoteRequest request, List<IFormFile>? files, CancellationToken ct)
    {
        var streams = new List<Stream>();
        var uploads = new List<NoteUpload>();

        try
        {
            foreach (var f in files ?? new List<IFormFile>())
            {
                if (f.Length == 0) continue;

                var stream = f.OpenReadStream();
                streams.Add(stream);
                uploads.Add(new NoteUpload(stream, f.FileName, f.ContentType));
            }

            return Ok(await _notes.DeliverAsync(id, uploads, request.Reply, ct));
        }
        finally
        {
            foreach (var s in streams) await s.DisposeAsync();
        }
    }

    [HttpPatch("api/teacher/notes/{id:int}/reject")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<TeacherNoteDetailsDto>> Reject(int id, RejectNoteRequest request, CancellationToken ct)
        => Ok(await _notes.RejectAsync(id, request.Reply, ct));
}