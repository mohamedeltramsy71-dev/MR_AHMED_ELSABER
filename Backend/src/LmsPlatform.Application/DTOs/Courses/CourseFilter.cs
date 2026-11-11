namespace LmsPlatform.Application.DTOs.Courses;

public class CourseFilter
{
    public string? Search { get; set; }
    public int? LevelId { get; set; }
    public bool? IsPublished { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}