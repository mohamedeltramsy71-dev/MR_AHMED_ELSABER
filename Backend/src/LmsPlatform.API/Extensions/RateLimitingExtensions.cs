using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LmsPlatform.API.Extensions;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services, IConfiguration config)
    {
        var section = config.GetSection(RateLimitOptions.SectionName);
        services.Configure<RateLimitOptions>(section);
        var opt = section.Get<RateLimitOptions>() ?? new RateLimitOptions();

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = WriteRejectionAsync;

            // حد عام: المستخدم المسجّل بمعرّفه، والزائر بالـ IP
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            {
                var userId = UserId(http);
                return userId is null
                    ? Fixed($"anon:{Ip(http)}", opt.AnonymousPerMinute)
                    : Fixed($"user:{userId}", opt.GeneralPerMinute);
            });

            o.AddPolicy("login", http => Fixed($"login:{Ip(http)}", opt.LoginPerMinute));
            o.AddPolicy("join", http => Fixed($"join:{UserId(http)?.ToString() ?? Ip(http)}", opt.JoinCodePerMinute));
            o.AddPolicy("chat", http => Fixed($"chat:{UserId(http)?.ToString() ?? Ip(http)}", opt.ChatMessagesPerMinute));
        });

        return services;
    }

    private static RateLimitPartition<string> Fixed(string key, int limit)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Max(1, limit),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });

    private static string Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static int? UserId(HttpContext http)
        => http.User.Identity?.IsAuthenticated == true
           && int.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken ct)
    {
        var http = context.HttpContext;

        int? retryAfter = null;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var ts))
            retryAfter = (int)Math.Ceiling(ts.TotalSeconds);

        if (retryAfter is not null)
            http.Response.Headers["Retry-After"] = retryAfter.Value.ToString(CultureInfo.InvariantCulture);

        http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RateLimiting")
            .LogWarning("Rate limited {Method} {Path} from {Ip}", http.Request.Method, http.Request.Path, Ip(http));

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "طلبات كثيرة، حاول بعد قليل"
        };
        problem.Extensions["code"] = ErrorCodes.RateLimited;
        if (retryAfter is not null) problem.Extensions["retryAfterSeconds"] = retryAfter.Value;
        problem.Extensions["traceId"] = Activity.Current?.Id ?? http.TraceIdentifier;

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await http.Response.WriteAsJsonAsync(problem, (JsonSerializerOptions?)null, "application/problem+json", ct);
    }
}