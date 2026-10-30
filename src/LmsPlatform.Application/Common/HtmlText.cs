using System.Text.RegularExpressions;
using Ganss.Xss;

namespace LmsPlatform.Application.Common;

public static class HtmlText
{
    /// تنظيف HTML من السكربتات والـ attributes الخطرة (لدروس النص)
    public static string Sanitize(string html) => new HtmlSanitizer().Sanitize(html);

    /// حذف الوسوم تمامًا من نص عادي (للتقييمات)
    public static string StripTags(string? text)
        => Regex.Replace(text ?? string.Empty, "<[^>]*>", string.Empty).Trim();
}