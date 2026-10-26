using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Students;

public class StudentDetailsDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public int? LevelId { get; set; }
    public string? LevelName { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public List<StudentCourseProgressDto> Courses { get; set; } = new();
    public List<StudentQuizResultDto> QuizResults { get; set; } = new();
    public List<StudentCertificateDto> Certificates { get; set; } = new();
}

public class StudentCourseProgressDto
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public decimal ProgressPercent { get; set; }
    public DateTime EnrolledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class StudentQuizResultDto
{
    public int AttemptId { get; set; }
    public string QuizTitle { get; set; } = null!;
    public string CourseTitle { get; set; } = null!;
    public int AttemptNumber { get; set; }
    public decimal? Percent { get; set; }
    public bool? IsPassed { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

public class StudentCertificateDto
{
    public int Id { get; set; }
    public string CourseTitle { get; set; } = null!;
    public string CertificateNumber { get; set; } = null!;
    public CertificateStatus Status { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
}