namespace LmsPlatform.Application.DTOs.Courses;

public class CreateCourseRequest
{
    public string Title { get; set; } = "";
    public int LevelId { get; set; }
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public bool CertificateEnabled { get; set; } = true;
}