namespace LmsPlatform.Application.Common;

public static class NoteTexts
{
    public static (string Title, string Body) Requested(string studentName, string courseTitle, string? message)
    {
        var note = Cut(message, 200);
        return ($"طلب مذكرة جديد من {studentName}",
            note is null ? $"كورس {courseTitle}" : $"كورس {courseTitle}: {note}");
    }

    public static (string Title, string Body) Delivered(string courseTitle, string? reply)
        => ($"تم تسليم مذكرة {courseTitle}",
            Cut(reply, 300) ?? "تم تسليم مذكرتك، حمّلها من صفحة مذكراتي");

    public static (string Title, string Body) Rejected(string courseTitle, string? reply)
        => ($"بخصوص طلب مذكرة {courseTitle}",
            Cut(reply, 300) ?? "للأسف لم يتم تسليم المذكرة المطلوبة");

    public static string DeliveredEmailBody(string? reply, IReadOnlyList<string> fileNames, bool attached)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(reply)) parts.Add(reply.Trim());

        parts.Add(attached
            ? "الملفات مرفقة بهذا الإيميل: " + string.Join("، ", fileNames)
            : "حجم الملفات كبير فلم تُرفق بالإيميل، حمّلها من صفحة مذكراتي بعد تسجيل الدخول.");

        return string.Join("\n\n", parts);
    }

    private static string? Cut(string? text, int max)
    {
        var t = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length == 0) return null;
        return t.Length <= max ? t : t[..(max - 3)] + "...";
    }
}