using LmsPlatform.Application.DTOs.StudentCourses;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/student")]
[Authorize(Policy = "StudentOnly")]
public class StudentLearningController : ControllerBase
{
    private readonly ILearningService _learning;
    private readonly IProgressService _progress;

    public StudentLearningController(ILearningService learning, IProgressService progress)
    {
        _learning = learning;
        _progress = progress;
    }

    [HttpGet("courses/{id:int}/learn")]
    public async Task<ActionResult<LearnDto>> Learn(int id, CancellationToken ct)
        => Ok(await _learning.GetLearnAsync(id, ct));

    [HttpPost("lessons/{id:int}/complete")]
    public async Task<ActionResult<LessonCompleteResultDto>> Complete(int id, CancellationToken ct)
        => Ok(await _progress.CompleteLessonAsync(id, ct));

    [HttpPut("lessons/{id:int}/position")]
    public async Task<IActionResult> SavePosition(int id, UpdatePositionRequest request, CancellationToken ct)
    {
        await _progress.SavePositionAsync(id, request.Seconds, ct);
        return NoContent();
    }

    [HttpGet("home")]
    public async Task<ActionResult<StudentHomeDto>> Home(CancellationToken ct)
        => Ok(await _learning.GetHomeAsync(ct));
}