namespace LmsPlatform.Application.DTOs.Courses;

public class UpdateCourseRequest
{
    public string Title { get; set; } = "";
    public int LevelId { get; set; }
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
}