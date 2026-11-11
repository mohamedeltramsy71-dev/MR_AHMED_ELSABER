namespace LmsPlatform.Application.DTOs.Courses;

public class CourseListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public int LevelId { get; set; }
    public string LevelName { get; set; } = null!;
    public string? ThumbnailUrl { get; set; }
    public bool IsPublished { get; set; }
    public int LessonsCount { get; set; }
    public int QuizzesCount { get; set; }
    public int StudentsCount { get; set; }
    public double? AverageRating { get; set; }
    public string AccessCode { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}