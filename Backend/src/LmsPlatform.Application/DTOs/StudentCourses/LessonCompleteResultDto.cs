namespace LmsPlatform.Application.DTOs.StudentCourses;

public class LessonCompleteResultDto
{
    public int LessonId { get; set; }
    public decimal ProgressPercent { get; set; }
    public bool CourseCompleted { get; set; }
    public bool CertificateAvailable { get; set; }
}