using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Infrastructure.Services;

public partial class EmailTemplateRenderer : IEmailTemplateRenderer
{
    private static readonly Dictionary<string, string> ButtonLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["StudentEnrolled"] = "فتح الكورس",
        ["ChatToTeacher"] = "فتح المحادثة",
        ["ChatToStudent"] = "فتح المحادثة",
        ["NoteRequested"] = "فتح الطلبات",
        ["NoteDelivered"] = "تحميل المذكرة",
        ["NoteRejected"] = "فتح مذكراتي",
        ["CertificateAvailable"] = "استلام الشهادة",
        ["CertificateClaimed"] = "فتح الشهادات",
        ["ReviewRequested"] = "تقييم الكورس",
        ["ReviewSubmitted"] = "فتح التقييمات",
        ["WelcomeStudent"] = "تسجيل الدخول"
    };

    private const string DefaultButton = "فتح المنصة";

    private readonly AppOptions _app;
    private readonly string _dir;
    private readonly ConcurrentDictionary<string, string?> _cache = new();

    // templatesDir للاختبارات فقط؛ في التشغيل الطبيعي مجلد EmailTemplates بجوار الـ dll
    public EmailTemplateRenderer(IOptions<AppOptions> app, string? templatesDir = null)
    {
        _app = app.Value;
        _dir = templatesDir ?? Path.Combine(AppContext.BaseDirectory, "EmailTemplates");
    }

    public RenderedEmail Render(string? template, EmailModel model)
    {
        var name = SafeName(template);

        var inner = Load(name) ?? Load("_default")
                    ?? throw new InvalidOperationException("قالب الإيميل الافتراضي غير موجود");
        var layout = Load("_layout")
                     ?? throw new InvalidOperationException("تخطيط الإيميل غير موجود");

        var rtl = !string.Equals(_app.DefaultLanguage, "en", StringComparison.OrdinalIgnoreCase);
        var url = Absolute(model.ActionPath);
        var label = ButtonLabels.TryGetValue(name ?? string.Empty, out var l) ? l : DefaultButton;

        var title = Enc(model.Title);
        var body = Enc(model.Body).Replace("\r\n", "\n").Replace("\n", "<br>");

        var content = Fill(inner, new Dictionary<string, string>
        {
            ["title"] = title,
            ["body"] = body,
            ["url"] = url is null ? string.Empty : Enc(url),
            ["buttonText"] = Enc(label),
            ["button"] = url is null ? string.Empty : ButtonHtml(url, label)
        });

        var html = Fill(layout, new Dictionary<string, string>
        {
            ["content"] = content,
            ["title"] = title,
            ["platform"] = Enc(_app.PlatformName),
            ["dir"] = rtl ? "rtl" : "ltr",
            ["align"] = rtl ? "right" : "left"
        });

        return new RenderedEmail(model.Title, html);
    }

    // ---------- Helpers ----------

    private static string ButtonHtml(string url, string label)
        => "<p style=\"margin:0 0 16px 0;\">" +
           $"<a href=\"{Enc(url)}\" style=\"display:inline-block;background:#1e3a8a;color:#ffffff;" +
           $"padding:10px 22px;border-radius:6px;text-decoration:none;font-weight:bold;\">{Enc(label)}</a></p>" +
           "<p style=\"margin:0;font-size:12px;color:#6b7280;word-break:break-all;\">" +
           $"إذا لم يعمل الزر، افتح هذا الرابط: {Enc(url)}</p>";

    // تمريرة واحدة: المحتوى المُدرَج لا يُعاد فحصه، فلا يُفسَّر نص المستخدم كقالب
    private static string Fill(string template, IReadOnlyDictionary<string, string> values)
        => Placeholder().Replace(template, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);

    private string? Load(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        return _cache.GetOrAdd(name, n =>
        {
            var path = Path.Combine(_dir, n + ".html");
            return File.Exists(path) ? File.ReadAllText(path) : null;
        });
    }

    // اسم القالب حروف وأرقام فقط (يمنع الخروج من المجلد)
    private static string? SafeName(string? template)
        => !string.IsNullOrWhiteSpace(template) && SafeNamePattern().IsMatch(template) ? template : null;

    private string? Absolute(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        path = path.Trim();

        if (Uri.TryCreate(path, UriKind.Absolute, out var abs)
            && (abs.Scheme == Uri.UriSchemeHttps || abs.Scheme == Uri.UriSchemeHttp))
            return abs.ToString();

        var baseUrl = (_app.PublicBaseUrl ?? string.Empty).Trim().TrimEnd('/');
        if (baseUrl.Length == 0) return null;

        return $"{baseUrl}/{path.TrimStart('/')}";
    }

    private static string Enc(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"^[A-Za-z0-9]+$")]
    private static partial Regex SafeNamePattern();
}