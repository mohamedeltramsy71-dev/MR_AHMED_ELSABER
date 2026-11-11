using System.Threading.RateLimiting;
using LmsPlatform.Application.Options;
using Microsoft.Extensions.Options;

namespace LmsPlatform.API.Hubs;

/// حد لكل (دالة، مستخدم) في الدقيقة. SendMessage له حد الرسائل، وباقي الدوال لها حد الكتابة والمقروء
public sealed class HubRateLimiter : IDisposable
{
    private const string MessageMethod = "SendMessage";

    private readonly PartitionedRateLimiter<string> _limiter;

    public HubRateLimiter(IOptions<RateLimitOptions> options)
    {
        var o = options.Value;

        _limiter = PartitionedRateLimiter.Create<string, string>(key =>
        {
            var limit = key.StartsWith(MessageMethod + ":", StringComparison.Ordinal)
                ? o.ChatMessagesPerMinute
                : o.TypingPerMinute;

            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, limit),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
        });
    }

    public bool TryAcquire(string method, int userId)
    {
        using var lease = _limiter.AttemptAcquire($"{method}:{userId}");
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}