using LmsPlatform.Application.Common.Exceptions;
using Microsoft.Extensions.Caching.Memory;

namespace LmsPlatform.Application.Common;

/// عدّاد محاولات فاشلة بقفل مؤقت (في الذاكرة، يُصفَّر عند Recycle)
public class AttemptTracker
{
    private readonly IMemoryCache _cache;
    private readonly int _maxFailures;
    private readonly TimeSpan _lockDuration;

    public AttemptTracker(IMemoryCache cache, int maxFailures, TimeSpan lockDuration)
    {
        _cache = cache;
        _maxFailures = maxFailures;
        _lockDuration = lockDuration;
    }

    public void EnsureNotLocked(string key, DateTime now)
    {
        if (_cache.TryGetValue(key, out State? s) && s!.LockedUntil > now)
        {
            throw new AppException(ErrorCodes.AccessCodeLocked,
                "تم قفل المحاولات مؤقتًا بسبب كثرة الأكواد الخاطئة، حاول لاحقًا", 429,
                new Dictionary<string, object?>
                {
                    ["retryAfterSeconds"] = (int)Math.Ceiling((s.LockedUntil!.Value - now).TotalSeconds)
                });
        }
    }

    /// يسجّل محاولة فاشلة ويرجّع عدد المحاولات المتبقية قبل القفل
    public int RegisterFailure(string key, DateTime now)
    {
        if (!_cache.TryGetValue(key, out State? s) || s is null
            || now - s.WindowStart > _lockDuration
            || (s.LockedUntil is not null && s.LockedUntil <= now))
        {
            s = new State { WindowStart = now };
        }

        s.Count++;
        if (s.Count >= _maxFailures) s.LockedUntil = now + _lockDuration;

        _cache.Set(key, s, _lockDuration);
        return Math.Max(0, _maxFailures - s.Count);
    }

    public void Reset(string key) => _cache.Remove(key);

    private sealed class State
    {
        public int Count { get; set; }
        public DateTime WindowStart { get; set; }
        public DateTime? LockedUntil { get; set; }
    }
}