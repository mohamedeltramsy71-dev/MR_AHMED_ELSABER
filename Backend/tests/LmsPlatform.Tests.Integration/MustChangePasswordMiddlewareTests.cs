using System.Security.Claims;
using LmsPlatform.API.Middleware;
using LmsPlatform.Application.Common;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace LmsPlatform.Tests.Integration;

public class MustChangePasswordMiddlewareTests
{
    private static DefaultHttpContext Ctx(string path, bool authenticated, bool mustChange)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Path = path;
        ctx.Response.Body = new MemoryStream();

        if (authenticated)
        {
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "3") };
            if (mustChange) claims.Add(new Claim(PasswordChangeGate.ClaimType, "true"));

            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        }

        return ctx;
    }

    private static async Task<bool> RunAsync(DefaultHttpContext ctx)
    {
        var nextCalled = false;
        var middleware = new MustChangePasswordMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(ctx);
        return nextCalled;
    }

    [Fact]
    public async Task MustChange_OnProtectedPath_IsBlockedWith403()
    {
        var ctx = Ctx("/api/student/explore", authenticated: true, mustChange: true);

        var next = await RunAsync(ctx);

        Assert.False(next);
        Assert.Equal(403, ctx.Response.StatusCode);

        ctx.Response.Body.Position = 0;
        var body = await new StreamReader(ctx.Response.Body).ReadToEndAsync();
        Assert.Contains("PASSWORD_CHANGE_REQUIRED", body);
    }

    [Theory]
    [InlineData("/api/auth/change-password")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/auth/logout")]
    public async Task MustChange_OnAllowedPath_PassesThrough(string path)
        => Assert.True(await RunAsync(Ctx(path, authenticated: true, mustChange: true)));

    [Fact]
    public async Task MustChange_CannotConnectToTheHub()
    {
        var ctx = Ctx("/hubs/app", authenticated: true, mustChange: true);

        Assert.False(await RunAsync(ctx));
        Assert.Equal(403, ctx.Response.StatusCode);
    }

    [Fact]
    public async Task NormalUser_PassesThrough()
        => Assert.True(await RunAsync(Ctx("/api/student/explore", authenticated: true, mustChange: false)));

    [Fact]
    public async Task Anonymous_PassesThrough_AuthIsHandledElsewhere()
        => Assert.True(await RunAsync(Ctx("/api/auth/login", authenticated: false, mustChange: false)));

    [Fact]
    public async Task MustChange_OnNonGuardedPath_PassesThrough()
        => Assert.True(await RunAsync(Ctx("/health", authenticated: true, mustChange: true)));
}