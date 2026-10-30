namespace LmsPlatform.Application.Options;

public class AppOptions
{
    public const string SectionName = "App";

    public string PublicBaseUrl { get; set; } = null!;
    public string DefaultLanguage { get; set; } = "ar";

    /// يظهر على الشهادة (اضبطه من الإعدادات لو عايز اسم مختلف)
    public string PlatformName { get; set; } = "منصة الكورسات";
}