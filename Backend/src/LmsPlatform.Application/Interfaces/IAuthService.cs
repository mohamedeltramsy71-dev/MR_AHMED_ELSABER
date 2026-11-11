using LmsPlatform.Application.DTOs.Auth;

namespace LmsPlatform.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, string? ip, CancellationToken ct = default);
    Task<LoginResponse> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
    Task<UserDto> GetMeAsync(CancellationToken ct = default);
    Task<LoginResponse> ChangePasswordAsync(ChangePasswordRequest request, string? ip, CancellationToken ct = default);
}