namespace LmsPlatform.Application.DTOs.Quizzes;

public class UpsertQuizRequest
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public int? SectionId { get; set; }
    public int PassingPercent { get; set; } = 60;
    public int? TimeLimitMinutes { get; set; }
    public int? MaxAttempts { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShowCorrectAnswers { get; set; } = true;
    public bool IsRequiredForCertificate { get; set; } = true;
}