using LmsPlatform.Domain.Common;
using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Domain.Entities;

public class User : BaseEntity, ISoftDeletable
{
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public UserRole Role { get; set; }
    public int? LevelId { get; set; }
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
    public int? CreatedByUserId { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public bool IsDeleted { get; set; }

    public Level? Level { get; set; }
    public User? CreatedByUser { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}