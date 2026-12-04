using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Reviews;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

/// تقييمات الكورسات للزوار قبل تسجيل الدخول
[ApiController]
[AllowAnonymous]
[Route("api/public/reviews")]
public class PublicReviewsController : ControllerBase
{
    private readonly IReviewService _reviews;

    public PublicReviewsController(IReviewService reviews) => _reviews = reviews;

    [HttpGet]
    public async Task<ActionResult<PagedResult<PublicReviewDto>>> List(
        [FromQuery] PublicReviewFilter filter, CancellationToken ct)
        => Ok(await _reviews.SearchPublicAsync(filter, ct));

    [HttpGet("summary")]
    public async Task<ActionResult<PublicReviewSummaryDto>> Summary(
        [FromQuery] int? courseId, CancellationToken ct)
        => Ok(await _reviews.GetPublicSummaryAsync(courseId, ct));
}