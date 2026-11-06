namespace LmsPlatform.Application.Common;

public static class PasswordChangeGate
{
    public const string ClaimType = "must_change_password";
    public const string ErrorCode = "PASSWORD_CHANGE_REQUIRED";

    // المسموح فقط لمن عليه تغيير كلمة المرور (اللي ما هو /api أو /hubs لا تمسّه البوابة)
    private static readonly string[] Allowed =
    {
        "/api/auth/change-password",
        "/api/auth/me",
        "/api/auth/logout",
        "/api/auth/refresh"
    };

    public static bool IsAllowed(string? path)
    {
        if (string.IsNullOrEmpty(path)) return true;

        var guarded = path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
                      || path.StartsWith("/hubs", StringComparison.OrdinalIgnoreCase);
        if (!guarded) return true;

        var p = path.TrimEnd('/');
        return Allowed.Any(a => string.Equals(p, a, StringComparison.OrdinalIgnoreCase));
    }
}