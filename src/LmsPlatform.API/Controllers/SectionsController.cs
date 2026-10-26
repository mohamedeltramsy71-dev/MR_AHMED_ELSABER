using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Authorize(Policy = "TeacherOnly")]
public class SectionsController : ControllerBase
{
    private readonly ISectionService _sections;

    public SectionsController(ISectionService sections) => _sections = sections;

    [HttpPost("api/courses/{courseId:int}/sections")]
    public async Task<ActionResult<SectionDto>> Create(int courseId, UpsertSectionRequest request, CancellationToken ct)
    {
        var dto = await _sections.CreateAsync(courseId, request, ct);
        return Created($"/api/sections/{dto.Id}", dto);
    }

    [HttpPut("api/sections/{id:int}")]
    public async Task<ActionResult<SectionDto>> Update(int id, UpsertSectionRequest request, CancellationToken ct)
        => Ok(await _sections.UpdateAsync(id, request, ct));

    [HttpDelete("api/sections/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _sections.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPut("api/courses/{courseId:int}/sections/reorder")]
    public async Task<IActionResult> Reorder(int courseId, List<ReorderItem> items, CancellationToken ct)
    {
        await _sections.ReorderAsync(courseId, items, ct);
        return NoContent();
    }
}