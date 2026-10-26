using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Courses;

public class UpsertLessonRequest
{
    public string Title { get; set; } = "";
    public LessonType LessonType { get; set; }
    public string? ContentUrl { get; set; }
    public string? TextContent { get; set; }
    public int? DurationSeconds { get; set; }
}