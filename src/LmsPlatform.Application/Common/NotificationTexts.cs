namespace LmsPlatform.Application.Common;

public static class NotificationTexts
{
    public static (string Title, string Body) StudentEnrolled(string studentName, string courseTitle)
        => ("تسجيل جديد", $"{studentName} سجّل في كورس {courseTitle}");

    public static (string Title, string Body) CertificateAvailable(string courseTitle)
        => ("مبروك! شهادتك جاهزة", $"أتممت كورس {courseTitle}، استلم شهادتك الآن");

    public static (string Title, string Body) ReviewRequested(string courseTitle)
        => ("شاركنا رأيك في الكورس", $"أنهيت كورس {courseTitle}، قيّمه لتساعدنا على التطوير");

    public static (string Title, string Body) CertificateClaimed(string studentName, string courseTitle, string number)
        => ($"{studentName} أنهى {courseTitle} واستلم الشهادة", $"رقم الشهادة: {number}");

    /// studentName = null أو فارغ يعني تقييمًا مجهولًا: لا يظهر أي اسم
    public static (string Title, string Body) ReviewSubmitted(string courseTitle, int rating,
        string? studentName, string? likedText, string? improveText)
    {
        var who = string.IsNullOrWhiteSpace(studentName) ? "طالب مجهول" : studentName;

        var comment = Cut(likedText, 120) ?? Cut(improveText, 120);
        var body = comment is null ? $"من {who}" : $"من {who}: {comment}";

        return ($"تقييم جديد على {courseTitle} ({rating}/5)", body);
    }

    private static string? Cut(string? text, int max)
    {
        var t = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length == 0) return null;
        return t.Length <= max ? t : t[..(max - 3)] + "...";
    }
}