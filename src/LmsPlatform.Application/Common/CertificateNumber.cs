using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace LmsPlatform.Application.Common;

public static class CertificateNumber
{
    private static readonly Regex Format = new(@"^LMS-\d{4}-[A-HJ-NP-Z2-9]{6}$", RegexOptions.Compiled);

    /// LMS-YYYY-XXXXXX (6 خانات عشوائية بدون الرموز الملتبسة 0 O 1 I)
    public static string Generate(int year)
    {
        Span<char> chars = stackalloc char[6];
        for (var i = 0; i < chars.Length; i++)
            chars[i] = CourseCode.Alphabet[RandomNumberGenerator.GetInt32(CourseCode.Alphabet.Length)];

        return $"LMS-{year}-{new string(chars)}";
    }

    public static string Normalize(string? input) => input?.Trim().ToUpperInvariant() ?? string.Empty;

    public static bool IsValidFormat(string? normalized)
        => normalized is not null && Format.IsMatch(normalized);
}