namespace LmsPlatform.Domain.Entities;

public class Quiz
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public int? SectionId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public byte PassingPercent { get; set; } = 60;
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShowCorrectAnswers { get; set; } = true;
    public bool IsRequiredForCertificate { get; set; } = true;
    public bool IsPublished { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public Course Course { get; set; } = null!;
    public Section? Section { get; set; }
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<QuizAttempt> Attempts { get; set; } = new List<QuizAttempt>();
}