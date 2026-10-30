using LmsPlatform.Application.DTOs.Quizzes;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/questions")]
[Authorize(Policy = "TeacherOnly")]
public class QuestionsController : ControllerBase
{
    private readonly IQuizService _quizzes;

    public QuestionsController(IQuizService quizzes) => _quizzes = quizzes;

    [HttpPut("{id:int}")]
    public async Task<ActionResult<QuestionDto>> Update(int id, UpsertQuestionRequest request, CancellationToken ct)
        => Ok(await _quizzes.UpdateQuestionAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _quizzes.DeleteQuestionAsync(id, ct);
        return NoContent();
    }
}