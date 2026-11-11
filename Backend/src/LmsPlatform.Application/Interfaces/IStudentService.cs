using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Students;

namespace LmsPlatform.Application.Interfaces;

public interface IStudentService
{
    Task<PagedResult<StudentListItemDto>> SearchAsync(StudentFilter filter, CancellationToken ct = default);
    Task<StudentListItemDto> CreateAsync(CreateStudentRequest request, CancellationToken ct = default);
    Task<StudentDetailsDto> GetDetailsAsync(int id, CancellationToken ct = default);
    Task<StudentListItemDto> UpdateAsync(int id, UpdateStudentRequest request, CancellationToken ct = default);
    Task ChangeLevelAsync(int id, int levelId, CancellationToken ct = default);
    Task SetStatusAsync(int id, bool isActive, CancellationToken ct = default);
    Task ResetPasswordAsync(int id, string newPassword, CancellationToken ct = default);
    Task SoftDeleteAsync(int id, CancellationToken ct = default);
}