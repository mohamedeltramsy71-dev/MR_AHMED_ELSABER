namespace LmsPlatform.Application.DTOs.Levels;

public class LevelDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public int StudentsCount { get; set; }
    public int CoursesCount { get; set; }
}