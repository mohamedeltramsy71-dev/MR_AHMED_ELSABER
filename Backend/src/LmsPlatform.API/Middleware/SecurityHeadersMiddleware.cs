namespace LmsPlatform.API.Middleware;

public class SecurityHeadersMiddleware
{
    // مرحلة المراقبة: المتصفح يبلّغ عن المخالفات في الـ Console بدون ما يمنع شيء.
    // بعد ما يخلص الفرونت ويتأكد إن الـ Console نضيف، غيّرها إلى "Content-Security-Policy".
    public const string CspHeaderName = "Content-Security-Policy-Report-Only";

    // Angular من نفس الموقع (self) + مشغّلات الفيديو المدعومة (YouTube / Vimeo / Google Drive)
    public static readonly string ContentSecurityPolicy = string.Join("; ", new[]
    {
        "default-src 'self'",
        "script-src 'self'",
        "style-src 'self' 'unsafe-inline'",
        "img-src 'self' data: blob: https://i.ytimg.com",
        "font-src 'self' data:",
        "connect-src 'self'",
        "media-src 'self'",
        "frame-src https://www.youtube-nocookie.com https://player.vimeo.com https://drive.google.com",
        "object-src 'none'",
        "base-uri 'self'",
        "form-action 'self'",
        "frame-ancestors 'none'"
    });

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public Task InvokeAsync(HttpContext ctx)
    {
        var h = ctx.Response.Headers;
        var isApi = ctx.Request.Path.StartsWithSegments("/api");

        h["X-Content-Type-Options"] = "nosniff";
        h["X-Frame-Options"] = "DENY";
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";

        if (isApi)
        {
            // ردود الـ API فيها بيانات شخصية: لا تُخزَّن (الـ Endpoints التي تحدد Cache-Control بنفسها تتفوّق)
            h["Cache-Control"] = "no-store";
        }
        else
        {
            // الـ CSP يخص الصفحات (Angular) لا ردود الـ JSON
            h[CspHeaderName] = ContentSecurityPolicy;
        }

        return _next(ctx);
    }
}