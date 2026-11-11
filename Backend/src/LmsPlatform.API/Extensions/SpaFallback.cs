using Microsoft.Extensions.FileProviders;

namespace LmsPlatform.API.Extensions;

/// يرجّع index.html لمسارات الـ Angular فقط. أي شيء يخص الـ API أو الملفات يبقى 404 حقيقي
public static class SpaFallback
{
    private static readonly string[] Reserved = { "/api", "/hubs", "/uploads", "/swagger", "/health", "/dev" };

    public static bool IsClientRoute(string method, PathString path)
    {
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method)) return false;

        if (Reserved.Any(r => path.StartsWithSegments(r, StringComparison.OrdinalIgnoreCase))) return false;

        // ملف مفقود (js/css/png...) = 404 حقيقي، لا نرجّع له صفحة HTML
        return !Path.HasExtension(path.Value);
    }

    public static async Task HandleAsync(HttpContext ctx)
    {
        if (!IsClientRoute(ctx.Request.Method, ctx.Request.Path))
        {
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var index = ctx.RequestServices.GetRequiredService<IWebHostEnvironment>()
            .WebRootFileProvider.GetFileInfo("index.html");

        if (!index.Exists)
        {
            ctx.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        ctx.Response.ContentType = "text/html; charset=utf-8";
        ctx.Response.Headers["Cache-Control"] = "no-cache";
        await ctx.Response.SendFileAsync(index);
    }
}