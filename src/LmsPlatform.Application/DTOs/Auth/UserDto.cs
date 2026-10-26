using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Auth;

public class UserDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public UserRole Role { get; set; }
    public int? LevelId { get; set; }
    public string? LevelName { get; set; }
    public bool MustChangePassword { get; set; }
    public string? AvatarUrl { get; set; }
}