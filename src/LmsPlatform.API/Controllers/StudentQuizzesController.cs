using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/student")]
[Authorize(Policy = "StudentOnly")]
public class StudentQuizzesController : ControllerBase
{
    private readonly IQuizAttemptService _attempts;

    public StudentQuizzesController(IQuizAttemptService attempts) => _attempts = attempts;

    [HttpGet("quizzes/{id:int}")]
    public async Task<ActionResult<StudentQuizDto>> Get(int id, CancellationToken ct)
        => Ok(await _attempts.GetForStudentAsync(id, ct));

    [HttpPost("quizzes/{id:int}/start")]
    public async Task<ActionResult<StartAttemptResponse>> Start(int id, CancellationToken ct)
        => Ok(await _attempts.StartAsync(id, ct));

    [HttpPost("attempts/{attemptId:int}/submit")]
    public async Task<ActionResult<AttemptResultDto>> Submit(int attemptId, SubmitAttemptRequest request, CancellationToken ct)
        => Ok(await _attempts.SubmitAsync(attemptId, request, ct));

    [HttpGet("attempts/{attemptId:int}")]
    public async Task<ActionResult<AttemptResultDto>> Result(int attemptId, CancellationToken ct)
        => Ok(await _attempts.GetResultAsync(attemptId, ct));
}