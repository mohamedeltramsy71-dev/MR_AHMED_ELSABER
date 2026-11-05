using LmsPlatform.Application.DTOs.Dashboard;

namespace LmsPlatform.Application.Interfaces;

public interface IDashboardService
{
    Task<TeacherDashboardDto> GetTeacherDashboardAsync(CancellationToken ct = default);
}