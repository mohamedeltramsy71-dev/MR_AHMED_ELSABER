using System.Diagnostics;
using System.Text.Json;
using LmsPlatform.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Middleware;

public class MustChangePasswordMiddleware
{
    private readonly RequestDelegate _next;

    public MustChangePasswordMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var user = ctx.User;

        if (user.Identity?.IsAuthenticated == true
            && user.HasClaim(PasswordChangeGate.ClaimType, "true")
            && !PasswordChangeGate.IsAllowed(ctx.Request.Path.Value))
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "يجب تغيير كلمة المرور أولًا"
            };
            problem.Extensions["code"] = PasswordChangeGate.ErrorCode;
            problem.Extensions["traceId"] = Activity.Current?.Id ?? ctx.TraceIdentifier;

            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(problem, (JsonSerializerOptions?)null, "application/problem+json");
            return;
        }

        await _next(ctx);
    }
}