using Microsoft.Extensions.Caching.Memory;

namespace LmsPlatform.Application.Common;

/// يمنع إغراق الإيميل: مسموح بإيميل واحد لكل مفتاح داخل النافذة الزمنية
public class EmailThrottle
{
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _window;

    public EmailThrottle(IMemoryCache cache, TimeSpan window)
    {
        _cache = cache;
        _window = window;
    }

    /// true لو مسموح الآن (ويُسجَّل كآخر إرسال)، false لو داخل النافذة
    public bool TryAcquire(string key, DateTime now)
    {
        if (_cache.TryGetValue(key, out DateTime last) && now - last < _window)
            return false;

        _cache.Set(key, now, _window);
        return true;
    }
}