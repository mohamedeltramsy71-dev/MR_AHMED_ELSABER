namespace LmsPlatform.Application.DTOs.StudentCourses;

public class ExploreItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string? ShortDescription { get; set; }
    public string? ThumbnailUrl { get; set; }
    public string LevelName { get; set; } = null!;
    public int LessonsCount { get; set; }
    public int QuizzesCount { get; set; }
    public bool IsEnrolled { get; set; }
    public decimal? ProgressPercent { get; set; }
}