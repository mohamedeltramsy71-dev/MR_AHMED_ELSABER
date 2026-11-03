using System.Net;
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

    /// نسخة نصية من HTML (للنص البديل في الإيميل)
    public static string ToPlainText(string? html)
    {
        var s = html ?? string.Empty;

        s = Regex.Replace(s, @"<(style|script|head)\b[^>]*>.*?</\1>", string.Empty,
            RegexOptions.Singleline | RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"<br\s*/?>|</(p|div|tr|h[1-6]|li)>", "\n", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, "<[^>]*>", string.Empty);
        s = WebUtility.HtmlDecode(s);
        s = Regex.Replace(s, @"[ \t\u00A0]+", " ");
        s = Regex.Replace(s, @" *\n *", "\n");
        s = Regex.Replace(s, @"\n{3,}", "\n\n");

        return s.Trim();
    }
}