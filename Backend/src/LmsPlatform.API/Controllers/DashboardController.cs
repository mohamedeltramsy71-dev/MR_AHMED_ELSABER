using LmsPlatform.Application.DTOs.Dashboard;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Controllers;

[ApiController]
[Route("api/teacher/dashboard")]
[Authorize(Policy = "TeacherOnly")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboard;

    public DashboardController(IDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet]
    public async Task<ActionResult<TeacherDashboardDto>> Get(CancellationToken ct)
        => Ok(await _dashboard.GetTeacherDashboardAsync(ct));
}