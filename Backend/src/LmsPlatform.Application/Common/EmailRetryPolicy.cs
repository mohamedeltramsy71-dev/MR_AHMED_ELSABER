namespace LmsPlatform.Application.Common;

public static class EmailRetryPolicy
{
    private static readonly TimeSpan[] Delays =
    {
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(60)
    };

    /// التأخير قبل المحاولة التالية بعد فشل المحاولة رقم attemptsSoFar (1 = الأولى)
    public static TimeSpan Delay(int attemptsSoFar)
        => Delays[Math.Clamp(attemptsSoFar, 1, Delays.Length) - 1];

    /// انتهت المحاولات (الافتراضي 5)
    public static bool IsExhausted(int attemptsSoFar, int maxAttempts)
        => attemptsSoFar >= Math.Max(1, maxAttempts);
}