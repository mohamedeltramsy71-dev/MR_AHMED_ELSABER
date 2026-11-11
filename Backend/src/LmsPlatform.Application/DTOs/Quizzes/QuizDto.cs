using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Quizzes;

public class QuizDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public int? SectionId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public byte PassingPercent { get; set; }
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShowCorrectAnswers { get; set; }
    public bool IsRequiredForCertificate { get; set; }
    public bool IsPublished { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasAttempts { get; set; }
    public decimal TotalPoints { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}

/// نسخة المدرس: فيها الإجابات الصحيحة
public class QuestionDto
{
    public int Id { get; set; }
    public string Text { get; set; } = null!;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; }
    public string? ImageUrl { get; set; }
    public string? Explanation { get; set; }
    public int SortOrder { get; set; }
    public List<OptionDto> Options { get; set; } = new();
}

public class OptionDto
{
    public int Id { get; set; }
    public string Text { get; set; } = null!;
    public bool IsCorrect { get; set; }
    public int SortOrder { get; set; }
}