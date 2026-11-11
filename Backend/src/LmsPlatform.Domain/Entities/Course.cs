using LmsPlatform.Domain.Common;
using static System.Collections.Specialized.BitVector32;

namespace LmsPlatform.Domain.Entities;

public class Course : BaseEntity, ISoftDeletable
{
    public int TeacherId { get; set; }
    public int LevelId { get; set; }
    public string Title { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? ThumbnailUrl { get; set; }
    public bool IsPublished { get; set; }
    public bool CertificateEnabled { get; set; } = true;
    public string AccessCode { get; set; } = null!;
    public DateTime AccessCodeUpdatedAt { get; set; }
    public bool ReviewRequiredForCertificate { get; set; }
    public int SortOrder { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }

    public User Teacher { get; set; } = null!;
    public Level Level { get; set; } = null!;
    public ICollection<Section> Sections { get; set; } = new List<Section>();
    public ICollection<Quiz> Quizzes { get; set; } = new List<Quiz>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}