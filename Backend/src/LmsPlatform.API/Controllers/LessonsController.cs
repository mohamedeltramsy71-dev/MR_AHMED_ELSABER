using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Authorize(Policy = "TeacherOnly")]
public class LessonsController : ControllerBase
{
    private readonly ILessonService _lessons;

    public LessonsController(ILessonService lessons) => _lessons = lessons;

    [HttpPost("api/sections/{sectionId:int}/lessons")]
    public async Task<ActionResult<LessonDto>> Create(int sectionId, UpsertLessonRequest request, CancellationToken ct)
    {
        var dto = await _lessons.CreateAsync(sectionId, request, ct);
        return Created($"/api/lessons/{dto.Id}", dto);
    }

    [HttpPut("api/lessons/{id:int}")]
    public async Task<ActionResult<LessonDto>> Update(int id, UpsertLessonRequest request, CancellationToken ct)
        => Ok(await _lessons.UpdateAsync(id, request, ct));

    [HttpDelete("api/lessons/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _lessons.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPut("api/sections/{sectionId:int}/lessons/reorder")]
    public async Task<IActionResult> Reorder(int sectionId, List<ReorderItem> items, CancellationToken ct)
    {
        await _lessons.ReorderAsync(sectionId, items, ct);
        return NoContent();
    }
}