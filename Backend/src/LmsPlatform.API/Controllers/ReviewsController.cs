using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Reviews;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviews;

    public ReviewsController(IReviewService reviews) => _reviews = reviews;

    // ---------- الطالب ----------

    [HttpGet("api/student/courses/{id:int}/review")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<MyReviewDto>> Mine(int id, CancellationToken ct)
        => Ok(await _reviews.GetMineAsync(id, ct));

    [HttpPost("api/student/courses/{id:int}/review")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<ReviewDto>> Create(int id, UpsertReviewRequest request, CancellationToken ct)
    {
        var dto = await _reviews.CreateAsync(id, request, ct);
        return Created($"/api/student/courses/{id}/review", dto);
    }

    [HttpPut("api/student/courses/{id:int}/review")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<ReviewDto>> Update(int id, UpsertReviewRequest request, CancellationToken ct)
        => Ok(await _reviews.UpdateAsync(id, request, ct));

    [HttpGet("api/student/reviews/pending")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<IReadOnlyList<PendingReviewDto>>> Pending(CancellationToken ct)
        => Ok(await _reviews.GetPendingAsync(ct));

    // ---------- المدرس ----------

    [HttpGet("api/teacher/reviews")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<PagedResult<TeacherReviewDto>>> TeacherList(
        [FromQuery] ReviewFilter filter, CancellationToken ct)
        => Ok(await _reviews.SearchAsync(filter, ct));

    [HttpGet("api/teacher/reviews/summary")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<ReviewSummaryDto>> Summary(
        [FromQuery] int? courseId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
        => Ok(await _reviews.GetSummaryAsync(courseId, from, to, ct));

    [HttpPatch("api/teacher/reviews/{id:int}/seen")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<IActionResult> MarkSeen(int id, CancellationToken ct)
    {
        await _reviews.MarkSeenAsync(id, ct);
        return NoContent();
    }

    [HttpPost("api/teacher/reviews/seen-all")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<IActionResult> MarkAllSeen([FromQuery] int? courseId, CancellationToken ct)
        => Ok(new { marked = await _reviews.MarkAllSeenAsync(courseId, ct) });
}