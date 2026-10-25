namespace LmsPlatform.Domain.Entities;

public class QuizAttempt
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    public int StudentId { get; set; }
    public int AttemptNumber { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public decimal? Score { get; set; }
    public decimal TotalPoints { get; set; }
    public decimal? Percent { get; set; }
    public bool? IsPassed { get; set; }

    public Quiz Quiz { get; set; } = null!;
    public User Student { get; set; } = null!;
    public ICollection<AttemptAnswer> Answers { get; set; } = new List<AttemptAnswer>();
}