using LmsPlatform.Application.DTOs.Levels;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/levels")]
[Authorize]
public class LevelsController : ControllerBase
{
    private readonly ILevelService _levels;

    public LevelsController(ILevelService levels) => _levels = levels;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LevelDto>>> GetAll(
        [FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(await _levels.GetAllAsync(includeInactive, ct));

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<LevelDto>> Create(UpsertLevelRequest request, CancellationToken ct)
    {
        var dto = await _levels.CreateAsync(request, ct);
        return Created($"/api/levels/{dto.Id}", dto);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<LevelDto>> Update(int id, UpsertLevelRequest request, CancellationToken ct)
        => Ok(await _levels.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _levels.DeleteAsync(id, ct);
        return NoContent();
    }
}