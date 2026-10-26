namespace LmsPlatform.Application.DTOs.Students;

public class StudentListItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public int? LevelId { get; set; }
    public string? LevelName { get; set; }
    public bool IsActive { get; set; }
    public int EnrollmentsCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}