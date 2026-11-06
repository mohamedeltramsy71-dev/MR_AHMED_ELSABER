using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.StudentCourses;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/student")]
[Authorize(Policy = "StudentOnly")]
public class StudentCoursesController : ControllerBase
{
    private readonly IEnrollmentService _enrollments;
    private readonly ICourseAccessService _access;

    public StudentCoursesController(IEnrollmentService enrollments, ICourseAccessService access)
    {
        _enrollments = enrollments;
        _access = access;
    }

    [HttpGet("explore")]
    public async Task<ActionResult<PagedResult<ExploreItemDto>>> Explore(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 12,
        CancellationToken ct = default)
        => Ok(await _enrollments.ExploreAsync(search, page, pageSize, ct));

    [HttpGet("courses/{id:int}")]
    public async Task<ActionResult<StudentCourseDetailsDto>> Details(int id, CancellationToken ct)
        => Ok(await _enrollments.GetCourseDetailsAsync(id, ct));

    [HttpPost("courses/{id:int}/enroll")]
    [EnableRateLimiting("join")]
    public async Task<ActionResult<EnrollResultDto>> Enroll(int id, JoinCourseRequest request, CancellationToken ct)
        => Ok(await _access.JoinAsync(id, request.AccessCode, ct));

    [HttpPost("courses/join")]
    [EnableRateLimiting("join")]
    public async Task<ActionResult<EnrollResultDto>> Join(JoinCourseRequest request, CancellationToken ct)
        => Ok(await _access.JoinAsync(null, request.AccessCode, ct));

    [HttpGet("my-courses")]
    public async Task<ActionResult<IReadOnlyList<MyCourseDto>>> MyCourses(CancellationToken ct)
        => Ok(await _enrollments.GetMyCoursesAsync(ct));
}