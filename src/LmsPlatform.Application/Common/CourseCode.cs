using System.Security.Cryptography;

namespace LmsPlatform.Application.Common;

public static class CourseCode
{
    // بدون الرموز الملتبسة: 0 O 1 I
    public const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public const int Length = 8;

    public static string Generate()
    {
        Span<char> chars = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        return new string(chars);
    }

    /// trim + أحرف كبيرة + إزالة الشرطة والمسافات
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        return new string(input
            .Where(c => c != '-' && !char.IsWhiteSpace(c))
            .Select(char.ToUpperInvariant)
            .ToArray());
    }

    public static bool IsValidFormat(string? normalized)
        => normalized is { Length: Length } && normalized.All(c => Alphabet.Contains(c));

    /// XXXX-XXXX للعرض
    public static string Format(string code)
        => code.Length == Length ? $"{code[..4]}-{code[4..]}" : code;
}