namespace LmsPlatform.Application.Common;

public static class NoteRules
{
    public const int MaxFiles = 5;
    public const int MaxTextLength = 1000;

    /// ملفات المذكرة تُرفق بالإيميل لو الإجمالي أقل من 10 MB، وإلا يُرسَل بدون مرفقات مع رابط التحميل
    public const long AttachLimitBytes = 10L * 1024 * 1024;

    public static bool ShouldAttach(long totalBytes) => totalBytes > 0 && totalBytes < AttachLimitBytes;
}