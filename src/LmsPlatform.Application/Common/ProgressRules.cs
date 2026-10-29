namespace LmsPlatform.Application.Common;

public static class ProgressRules
{
    /// الدروس المكتملة ÷ الإجمالي × 100 (مقرّبة لرقمين)
    public static decimal Percent(int completed, int total)
    {
        if (total <= 0) return 0;
        var c = Math.Clamp(completed, 0, total);
        return Math.Round(c * 100m / total, 2);
    }

    /// الكورس منتهٍ: كل الدروس مكتملة + نجاح في كل كويز مطلوب
    public static bool IsCourseCompleted(int totalLessons, int completedLessons,
        IReadOnlyCollection<int> requiredQuizIds, IReadOnlyCollection<int> passedQuizIds)
        => totalLessons > 0
           && completedLessons >= totalLessons
           && requiredQuizIds.All(passedQuizIds.Contains);
}