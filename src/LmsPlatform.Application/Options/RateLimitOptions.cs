namespace LmsPlatform.Application.Options;

public class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    /// login وrefresh: لكل IP في الدقيقة
    public int LoginPerMinute { get; set; } = 10;

    /// الانضمام بكود الكورس: لكل طالب في الدقيقة
    public int JoinCodePerMinute { get; set; } = 5;

    /// رسائل الشات: لكل مستخدم في الدقيقة (REST والـ Hub)
    public int ChatMessagesPerMinute { get; set; } = 30;

    /// مؤشر الكتابة وتعليم المقروء في الـ Hub: لكل مستخدم في الدقيقة
    public int TypingPerMinute { get; set; } = 120;

    /// حد عام لكل مستخدم مسجّل في الدقيقة
    public int GeneralPerMinute { get; set; } = 300;

    /// حد عام لكل IP بدون تسجيل دخول في الدقيقة
    public int AnonymousPerMinute { get; set; } = 120;
}