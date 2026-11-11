using System.Text.RegularExpressions;

namespace LmsPlatform.API.Extensions;

public static partial class StaticCachePolicy
{
    public static string CacheControlFor(PathString path)
    {
        var value = path.Value ?? "/";

        // ملفات الرفع بأسماء GUID: كل رفع باسم جديد، فلا خطر من الكاش الطويل
        if (value.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return "public, max-age=2592000, immutable";

        // ملفات الـ Angular المبنية (الاسم فيه Hash): آمنة للكاش لسنة
        if (HashedAsset().IsMatch(value))
            return "public, max-age=31536000, immutable";

        // index.html وأي ملف آخر: يتحقق من التغيير (ETag) قبل الاستخدام
        return "no-cache";
    }

    // main-UWNQ6X3H.js  (esbuild)  أو  main.0a1b2c3d4e5f6a7b.js  (webpack)
    [GeneratedRegex(@"[.\-](?:[A-Z0-9]{8}|[a-f0-9]{16,20})\.(?:js|css|woff2?|ttf)$")]
    private static partial Regex HashedAsset();
}