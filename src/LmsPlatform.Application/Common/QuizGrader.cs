namespace LmsPlatform.Application.Common;

public record QuestionKey(int Id, decimal Points, IReadOnlySet<int> CorrectOptionIds);

public record GradedQuestion(int QuestionId, decimal Points, bool IsCorrect);

public record GradeResult(decimal Score, decimal TotalPoints, decimal Percent, bool IsPassed,
    IReadOnlyList<GradedQuestion> Questions);

public static class QuizGrader
{
    /// السؤال يُصحَّح بدرجة كاملة فقط لو الاختيارات المحددة = الصحيحة بالضبط (بدون نقص أو زيادة)
    public static GradeResult Grade(IReadOnlyList<QuestionKey> questions,
        IReadOnlyDictionary<int, IReadOnlySet<int>> answers, int passingPercent)
    {
        decimal total = 0, score = 0;
        var details = new List<GradedQuestion>(questions.Count);

        foreach (var q in questions)
        {
            total += q.Points;

            var correct = q.CorrectOptionIds.Count > 0
                          && answers.TryGetValue(q.Id, out var selected)
                          && selected.SetEquals(q.CorrectOptionIds);

            if (correct) score += q.Points;
            details.Add(new GradedQuestion(q.Id, q.Points, correct));
        }

        var percent = total <= 0 ? 0 : Math.Round(score * 100m / total, 2);

        // المقارنة على القيمة غير المقرّبة حتى لا يُنجَّح طالب بسبب التقريب
        var passed = total > 0 && score * 100m >= passingPercent * total;

        return new GradeResult(score, total, percent, passed, details);
    }
}