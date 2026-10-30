namespace LmsPlatform.Application.DTOs.Quizzes;

public class SubmitAttemptRequest
{
    public List<AnswerItem> Answers { get; set; } = new();
}

public class AnswerItem
{
    public int QuestionId { get; set; }
    public List<int> OptionIds { get; set; } = new();
}