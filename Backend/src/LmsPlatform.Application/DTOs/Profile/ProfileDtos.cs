using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Profile;

public class ProfileDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public UserRole Role { get; set; }

    /// للطالب فقط (للعرض)
    public string? LevelName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpdateProfileRequest
{
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }

    /// المدرس فقط. الطالب لو بعت إيميلًا مختلفًا يُرفض
    public string? Email { get; set; }
}