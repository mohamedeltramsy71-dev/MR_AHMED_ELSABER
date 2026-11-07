namespace LmsPlatform.API.Extensions;

public record StartupCheckResult(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings);

/// فحص الإعدادات عند الإقلاع في غير Development. لا يطبع قيم الأسرار أبدًا
public static class StartupChecks
{
    private static readonly string[] PlaceholderHosts = { "localhost", "127.0.0.1", "example.com", "www.example.com" };

    public static StartupCheckResult Validate(IConfiguration config)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        var key = config["Jwt:Key"] ?? string.Empty;
        if (key.Length < 32)
            errors.Add("Jwt:Key must be at least 32 characters.");
        else if (IsPlaceholder(key) || key.StartsWith("dev-only", StringComparison.OrdinalIgnoreCase))
            errors.Add("Jwt:Key still has a development or placeholder value.");

        var connection = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connection) || IsPlaceholder(connection))
            errors.Add("ConnectionStrings:Default is missing or still a placeholder.");

        var baseUrl = config["App:PublicBaseUrl"] ?? string.Empty;
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            errors.Add("App:PublicBaseUrl must be an absolute https URL.");
        else if (PlaceholderHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
            errors.Add("App:PublicBaseUrl still points to localhost or example.com.");

        var seedPassword = config["Seed:TeacherPassword"] ?? string.Empty;
        if (seedPassword.Length == 0 || IsPlaceholder(seedPassword) || seedPassword == "Teacher#1234")
            errors.Add("Seed:TeacherPassword must be set to a strong temporary value.");

        var seedEmail = config["Seed:TeacherEmail"] ?? string.Empty;
        if (seedEmail.Length == 0 || IsPlaceholder(seedEmail)
            || seedEmail.EndsWith("@example.com", StringComparison.OrdinalIgnoreCase))
            warnings.Add("Seed:TeacherEmail looks like a placeholder.");

        var mailUser = config["Email:UserName"] ?? string.Empty;
        var mailPassword = config["Email:Password"] ?? string.Empty;
        if (mailUser.Length == 0 || mailPassword.Length == 0 || IsPlaceholder(mailUser) || IsPlaceholder(mailPassword))
            warnings.Add("Email is not configured: queued emails will be marked as failed.");

        return new StartupCheckResult(errors, warnings);
    }

    // قيمة مثل <host> أو <random-secret>
    private static bool IsPlaceholder(string value) => value.Contains('<') && value.Contains('>');
}