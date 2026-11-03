namespace LmsPlatform.Application.Common;

public static class EmailTypos
{
    private static readonly Dictionary<string, string> Domains = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gamil.com"] = "gmail.com",
        ["gmial.com"] = "gmail.com",
        ["gmai.com"] = "gmail.com",
        ["gmal.com"] = "gmail.com",
        ["gnail.com"] = "gmail.com",
        ["gmaill.com"] = "gmail.com",
        ["gmeil.com"] = "gmail.com",
        ["gmail.con"] = "gmail.com",
        ["gmail.co"] = "gmail.com",
        ["hotmial.com"] = "hotmail.com",
        ["hotmal.com"] = "hotmail.com",
        ["hotmai.com"] = "hotmail.com",
        ["hotmail.co"] = "hotmail.com",
        ["yaho.com"] = "yahoo.com",
        ["yahooo.com"] = "yahoo.com",
        ["yhoo.com"] = "yahoo.com",
        ["yahoo.co"] = "yahoo.com",
        ["outlok.com"] = "outlook.com",
        ["outloook.com"] = "outlook.com",
        ["outlook.co"] = "outlook.com"
    };

    /// العنوان بعد التصحيح لو الدومين خطأ إملائي شائع، وإلا null
    public static string? Suggest(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;

        var at = email.LastIndexOf('@');
        if (at <= 0 || at == email.Length - 1) return null;

        var domain = email[(at + 1)..].Trim();
        return Domains.TryGetValue(domain, out var fix) ? email[..(at + 1)] + fix : null;
    }
}