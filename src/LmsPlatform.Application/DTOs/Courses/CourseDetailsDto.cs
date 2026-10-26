namespace LmsPlatform.Application.DTOs.Courses;

public class CourseDetailsDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public int LevelId { get; set; }
    public string LevelName { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public bool IsPublished { get; set; }
    public bool CertificateEnabled { get; set; }
    public bool ReviewRequiredForCertificate { get; set; }
    public string AccessCode { get; set; } = null!;
    public DateTime AccessCodeUpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<SectionDto> Sections { get; set; } = new();
    public List<QuizSummaryDto> GeneralQuizzes { get; set; } = new();
}