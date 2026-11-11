namespace LmsPlatform.Application.DTOs.Courses;

public class SectionDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public int SortOrder { get; set; }
    public List<LessonDto> Lessons { get; set; } = new();
    public List<QuizSummaryDto> Quizzes { get; set; } = new();
}

public class QuizSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public int? SectionId { get; set; }
    public bool IsPublished { get; set; }
    public byte PassingPercent { get; set; }
    public bool IsRequiredForCertificate { get; set; }
    public int QuestionsCount { get; set; }
    public int SortOrder { get; set; }
}