using Ganss.Xss;

namespace LmsPlatform.Application.Common;

public static class HtmlText
{
    /// تنظيف HTML من السكربتات والـ attributes الخطرة
    public static string Sanitize(string html) => new HtmlSanitizer().Sanitize(html);
}