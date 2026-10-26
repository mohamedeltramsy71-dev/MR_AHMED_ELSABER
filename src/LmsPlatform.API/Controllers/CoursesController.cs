using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize(Policy = "TeacherOnly")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courses;
    private readonly ICourseAccessService _access;

    public CoursesController(ICourseService courses, ICourseAccessService access)
    {
        _courses = courses;
        _access = access;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CourseListItemDto>>> Search(
        [FromQuery] CourseFilter filter, CancellationToken ct)
        => Ok(await _courses.SearchAsync(filter, ct));

    [HttpPost]
    public async Task<ActionResult<CourseDetailsDto>> Create(CreateCourseRequest request, CancellationToken ct)
    {
        var dto = await _courses.CreateAsync(request, ct);
        return Created($"/api/courses/{dto.Id}", dto);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseDetailsDto>> Get(int id, CancellationToken ct)
        => Ok(await _courses.GetAsync(id, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CourseDetailsDto>> Update(int id, UpdateCourseRequest request, CancellationToken ct)
        => Ok(await _courses.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _courses.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id, CancellationToken ct)
    {
        await _courses.PublishAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:int}/unpublish")]
    public async Task<IActionResult> Unpublish(int id, CancellationToken ct)
    {
        await _courses.UnpublishAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/access-code/regenerate")]
    public async Task<ActionResult<AccessCodeDto>> RegenerateCode(int id, CancellationToken ct)
        => Ok(await _access.RegenerateAsync(id, ct));

    [HttpPatch("{id:int}/settings")]
    public async Task<IActionResult> UpdateSettings(int id, CourseSettingsRequest request, CancellationToken ct)
    {
        await _courses.UpdateSettingsAsync(id, request, ct);
        return NoContent();
    }

    [HttpGet("{id:int}/students")]
    public async Task<ActionResult<IReadOnlyList<CourseStudentDto>>> Students(int id, CancellationToken ct)
        => Ok(await _courses.GetStudentsAsync(id, ct));
}