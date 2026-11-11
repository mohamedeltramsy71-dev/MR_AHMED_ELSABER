using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Students;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/students")]
[Authorize(Policy = "TeacherOnly")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _students;

    public StudentsController(IStudentService students) => _students = students;

    [HttpGet]
    public async Task<ActionResult<PagedResult<StudentListItemDto>>> Search(
        [FromQuery] StudentFilter filter, CancellationToken ct)
        => Ok(await _students.SearchAsync(filter, ct));

    [HttpPost]
    public async Task<ActionResult<StudentListItemDto>> Create(CreateStudentRequest request, CancellationToken ct)
    {
        var dto = await _students.CreateAsync(request, ct);
        return Created($"/api/students/{dto.Id}", dto);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StudentDetailsDto>> Get(int id, CancellationToken ct)
        => Ok(await _students.GetDetailsAsync(id, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<StudentListItemDto>> Update(int id, UpdateStudentRequest request, CancellationToken ct)
        => Ok(await _students.UpdateAsync(id, request, ct));

    [HttpPatch("{id:int}/level")]
    public async Task<IActionResult> ChangeLevel(int id, ChangeLevelRequest request, CancellationToken ct)
    {
        await _students.ChangeLevelAsync(id, request.LevelId, ct);
        return NoContent();
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, SetStatusRequest request, CancellationToken ct)
    {
        await _students.SetStatusAsync(id, request.IsActive, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken ct)
    {
        await _students.ResetPasswordAsync(id, request.NewPassword, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _students.SoftDeleteAsync(id, ct);
        return NoContent();
    }
}