namespace LmsPlatform.Application.Options;

public class VideoOptions
{
    public const string SectionName = "Video";

    // مزوّدو الفيديو المعتمدون (Bunny Stream افتراضيًا)
    public static readonly string[] DefaultHosts =
        { "iframe.mediadelivery.net", "player.mediadelivery.net" };

    // فارغ = نستخدم DefaultHosts
    public string[] AllowedHosts { get; set; } = Array.Empty<string>();
}