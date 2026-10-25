using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Domain.Entities;

public class Question
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    public string Text { get; set; } = null!;
    public QuestionType QuestionType { get; set; }
    public decimal Points { get; set; } = 1;
    public string? ImageUrl { get; set; }
    public string? Explanation { get; set; }
    public int SortOrder { get; set; }

    public Quiz Quiz { get; set; } = null!;
    public ICollection<QuestionOption> Options { get; set; } = new List<QuestionOption>();
}