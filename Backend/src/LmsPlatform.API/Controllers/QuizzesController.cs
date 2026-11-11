using LmsPlatform.Application.DTOs.Courses;
using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Authorize(Policy = "TeacherOnly")]
public class QuizzesController : ControllerBase
{
    private readonly IQuizService _quizzes;

    public QuizzesController(IQuizService quizzes) => _quizzes = quizzes;

    [HttpPost("api/courses/{courseId:int}/quizzes")]
    public async Task<ActionResult<QuizDto>> Create(int courseId, UpsertQuizRequest request, CancellationToken ct)
    {
        var dto = await _quizzes.CreateAsync(courseId, request, ct);
        return Created($"/api/quizzes/{dto.Id}", dto);
    }

    [HttpGet("api/quizzes/{id:int}")]
    public async Task<ActionResult<QuizDto>> Get(int id, CancellationToken ct)
        => Ok(await _quizzes.GetAsync(id, ct));

    [HttpPut("api/quizzes/{id:int}")]
    public async Task<ActionResult<QuizDto>> Update(int id, UpsertQuizRequest request, CancellationToken ct)
        => Ok(await _quizzes.UpdateAsync(id, request, ct));

    [HttpDelete("api/quizzes/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _quizzes.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("api/quizzes/{id:int}/publish")]
    public async Task<IActionResult> Publish(int id, CancellationToken ct)
    {
        await _quizzes.PublishAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("api/quizzes/{id:int}/unpublish")]
    public async Task<IActionResult> Unpublish(int id, CancellationToken ct)
    {
        await _quizzes.UnpublishAsync(id, ct);
        return NoContent();
    }

    [HttpPost("api/quizzes/{id:int}/questions")]
    public async Task<ActionResult<QuestionDto>> AddQuestion(int id, UpsertQuestionRequest request, CancellationToken ct)
    {
        var dto = await _quizzes.AddQuestionAsync(id, request, ct);
        return Created($"/api/questions/{dto.Id}", dto);
    }

    [HttpPut("api/quizzes/{id:int}/questions/reorder")]
    public async Task<IActionResult> ReorderQuestions(int id, List<ReorderItem> items, CancellationToken ct)
    {
        await _quizzes.ReorderQuestionsAsync(id, items, ct);
        return NoContent();
    }

    [HttpGet("api/quizzes/{id:int}/attempts")]
    public async Task<ActionResult<QuizAttemptsReportDto>> Attempts(
        int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await _quizzes.GetAttemptsAsync(id, page, pageSize, ct));
}