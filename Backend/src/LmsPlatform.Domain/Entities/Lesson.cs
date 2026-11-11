using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Domain.Entities;

public class Lesson
{
    public int Id { get; set; }
    public int SectionId { get; set; }
    public string Title { get; set; } = null!;
    public LessonType LessonType { get; set; }
    public string? ContentUrl { get; set; }
    public string? TextContent { get; set; }
    public int? DurationSeconds { get; set; }
    public int SortOrder { get; set; }

    public Section Section { get; set; } = null!;
}