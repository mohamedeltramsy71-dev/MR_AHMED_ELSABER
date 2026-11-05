using LmsPlatform.Application.DTOs.Profile;

namespace LmsPlatform.Application.Interfaces;

public interface IProfileService
{
    Task<ProfileDto> GetAsync(CancellationToken ct = default);
    Task<ProfileDto> UpdateAsync(UpdateProfileRequest request, CancellationToken ct = default);

    /// يرجّع رابط الصورة الجديدة
    Task<string> SetAvatarAsync(Stream file, string fileName, string? contentType, CancellationToken ct = default);
}