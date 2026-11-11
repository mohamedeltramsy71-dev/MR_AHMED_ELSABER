namespace LmsPlatform.Application.DTOs.StudentCourses;

public class StudentHomeDto
{
    public HomeCourseDto? LastCourse { get; set; }
    public int AvailableCertificates { get; set; }
    public int PendingReviews { get; set; }
    public int UnreadNotifications { get; set; }
    public int UnreadMessages { get; set; }
}

public class HomeCourseDto
{
    public int CourseId { get; set; }
    public string Title { get; set; } = null!;
    public string? ThumbnailUrl { get; set; }
    public decimal ProgressPercent { get; set; }
    public int? ResumeLessonId { get; set; }
}