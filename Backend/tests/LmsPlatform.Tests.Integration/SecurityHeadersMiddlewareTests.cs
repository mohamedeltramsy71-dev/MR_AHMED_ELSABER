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
}