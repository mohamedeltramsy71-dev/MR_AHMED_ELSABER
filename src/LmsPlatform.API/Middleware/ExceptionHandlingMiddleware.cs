using System.Diagnostics;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace LmsPlatform.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            await HandleAsync(ctx, ex);
        }
    }

    private async Task HandleAsync(HttpContext ctx, Exception ex)
    {
        var traceId = Activity.Current?.Id ?? ctx.TraceIdentifier;
        var problem = new ProblemDetails();

        switch (ex)
        {
            case ValidationFailedException v:
                problem.Status = v.StatusCode;
                problem.Title = "Validation failed";
                problem.Extensions["code"] = v.Code;
                problem.Extensions["errors"] = v.Errors;
                break;

            case AppException a:
                problem.Status = a.StatusCode;
                problem.Title = a.Message;
                problem.Extensions["code"] = a.Code;
                if (a.Extensions != null)
                    foreach (var kv in a.Extensions) problem.Extensions[kv.Key] = kv.Value;
                break;

            case BadHttpRequestException b when b.StatusCode == 413:
                problem.Status = 413;
                problem.Title = "File too large";
                problem.Extensions["code"] = ErrorCodes.FileTooLarge;
                break;

            default:
                _logger.LogError(ex, "Unhandled exception. TraceId: {TraceId}", traceId);
                problem.Status = 500;
                problem.Title = "حدث خطأ غير متوقع";
                problem.Extensions["code"] = "INTERNAL_ERROR";
                break;
        }

        problem.Extensions["traceId"] = traceId;

        if (ctx.Response.HasStarted) return;
        ctx.Response.Clear();
        ctx.Response.StatusCode = problem.Status ?? 500;
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
    }
}