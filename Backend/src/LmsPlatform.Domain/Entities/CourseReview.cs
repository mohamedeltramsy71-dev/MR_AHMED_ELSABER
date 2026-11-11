namespace LmsPlatform.Domain.Entities;

public class CourseReview
{
    public int Id { get; set; }
    public int EnrollmentId { get; set; }
    public int CourseId { get; set; }
    public int StudentId { get; set; }
    public byte Rating { get; set; }
    public byte? ContentRating { get; set; }
    public byte? ExplanationRating { get; set; }
    public string? LikedText { get; set; }
    public string? ImproveText { get; set; }
    public bool? WouldRecommend { get; set; }
    public bool IsAnonymous { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? TeacherSeenAt { get; set; }

    public Enrollment Enrollment { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public User Student { get; set; } = null!;
}