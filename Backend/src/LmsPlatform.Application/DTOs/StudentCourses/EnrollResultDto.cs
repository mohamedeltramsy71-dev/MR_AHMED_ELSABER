namespace LmsPlatform.Application.DTOs.StudentCourses;

public class EnrollResultDto
{
    public int EnrollmentId { get; set; }
    public int CourseId { get; set; }
    public bool AlreadyEnrolled { get; set; }
}