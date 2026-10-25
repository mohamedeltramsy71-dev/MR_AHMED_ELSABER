namespace LmsPlatform.Application.Options;

public class AppOptions
{
    public const string SectionName = "App";

    public string PublicBaseUrl { get; set; } = null!;
    public string DefaultLanguage { get; set; } = "ar";
}