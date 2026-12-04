using LmsPlatform.Application.Common;

namespace LmsPlatform.Application.Options;

public class VideoOptions
{
    public const string SectionName = "Video";

    // أسماء المزوّدين المسموحين (YouTube, Vimeo, GoogleDrive). فارغ = كلهم.
    public string[] AllowedProviders { get; set; } = Array.Empty<string>();

    public IReadOnlySet<VideoProvider> ResolveProviders()
    {
        var set = new HashSet<VideoProvider>();

        foreach (var name in AllowedProviders)
            if (Enum.TryParse<VideoProvider>(name, ignoreCase: true, out var parsed))
                set.Add(parsed);

        if (set.Count == 0)
            foreach (var all in Enum.GetValues<VideoProvider>())
                set.Add(all);

        return set;
    }
}