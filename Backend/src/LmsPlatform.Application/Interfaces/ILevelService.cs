using LmsPlatform.Application.DTOs.Levels;

namespace LmsPlatform.Application.Interfaces;

public interface ILevelService
{
    Task<IReadOnlyList<LevelDto>> GetAllAsync(bool includeInactive, CancellationToken ct = default);
    Task<LevelDto> CreateAsync(UpsertLevelRequest request, CancellationToken ct = default);
    Task<LevelDto> UpdateAsync(int id, UpsertLevelRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}