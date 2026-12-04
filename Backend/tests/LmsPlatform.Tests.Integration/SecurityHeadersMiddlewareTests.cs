using LmsPlatform.API.Middleware;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class SecurityHeadersMiddlewareTests
{
    private static async Task<DefaultHttpContext> RunAsync(string path, Action<HttpContext>? downstream = null)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = path;

        var middleware = new SecurityHeadersMiddleware(c =>
        {
            downstream?.Invoke(c);
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(ctx);
        return ctx;
    }

    [Fact]
    public async Task AddsTheBasicHeaders()
    {
        var h = (await RunAsync("/api/courses")).Response.Headers;

        Assert.Equal("nosniff", h["X-Content-Type-Options"]);
        Assert.Equal("DENY", h["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", h["Referrer-Policy"]);
        Assert.Contains("camera=()", h["Permissions-Policy"].ToString());
    }

    [Fact]
    public async Task ApiResponses_AreNotCached()
        => Assert.Equal("no-store", (await RunAsync("/api/students")).Response.Headers["Cache-Control"]);

    [Fact]
    public async Task NonApiPaths_AreNotForcedToNoStore()
        => Assert.False((await RunAsync("/uploads/courses/a.jpg")).Response.Headers.ContainsKey("Cache-Control"));

    [Fact]
    public async Task Downstream_CanOverrideCacheControl()
    {
        var ctx = await RunAsync("/api/student/lessons/2/file",
            c => c.Response.Headers["Cache-Control"] = "private, no-store");

        Assert.Equal("private, no-store", ctx.Response.Headers["Cache-Control"]);
    }

    [Fact]
    public async Task CallsTheNextMiddleware()
    {
        var called = false;
        await RunAsync("/api/x", _ => called = true);

        Assert.True(called);
    }

    // ---------- CSP ----------

    [Theory]
    [InlineData("/")]
    [InlineData("/courses/5/learn")]
    [InlineData("/uploads/courses/a.jpg")]
    public async Task PagesAndStaticFiles_GetTheCsp(string path)
    {
        var h = (await RunAsync(path)).Response.Headers;

        Assert.Equal(SecurityHeadersMiddleware.ContentSecurityPolicy, h[SecurityHeadersMiddleware.CspHeaderName]);
    }

    [Fact]
    public async Task ApiResponses_DoNotGetTheCsp()
        => Assert.False((await RunAsync("/api/courses")).Response.Headers.ContainsKey(SecurityHeadersMiddleware.CspHeaderName));

    [Fact]
    public void Csp_AllowsOnlyTheSupportedVideoProviders()
    {
        var csp = SecurityHeadersMiddleware.ContentSecurityPolicy;
        var frameSrc = csp.Split("; ").Single(d => d.StartsWith("frame-src "));

        Assert.Equal(
            "frame-src https://www.youtube-nocookie.com https://player.vimeo.com https://drive.google.com",
            frameSrc);
        Assert.Contains("img-src 'self' data: blob: https://i.ytimg.com", csp);
    }

    [Fact]
    public void Csp_IsStrictWhereItMatters()
    {
        var csp = SecurityHeadersMiddleware.ContentSecurityPolicy;

        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("script-src 'self'", csp);
        Assert.DoesNotContain("unsafe-eval", csp);
        Assert.DoesNotContain("script-src 'self' 'unsafe-inline'", csp);
        Assert.Contains("object-src 'none'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
    }
}