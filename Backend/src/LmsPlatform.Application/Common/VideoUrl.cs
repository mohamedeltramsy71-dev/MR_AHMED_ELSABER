using System.Text.RegularExpressions;

namespace LmsPlatform.Application.Common;

public enum VideoProvider { YouTube, Vimeo, GoogleDrive }

public sealed record ParsedVideo(VideoProvider Provider, string VideoId, string EmbedUrl)
{
    public string ProviderName => Provider switch
    {
        VideoProvider.YouTube => "youtube",
        VideoProvider.Vimeo => "vimeo",
        _ => "drive"
    };
}

/// <summary>
/// يحلل رابط الفيديو (YouTube / Vimeo / Google Drive) ويرجّع المزوّد والـ ID ورابط التضمين.
/// https فقط، والمضيف يُطابق تمامًا، ولا userinfo، والـ ID يُتحقق منه بنمط صارم.
/// </summary>
public static class VideoUrl
{
    private static readonly Regex YouTubeId = new("^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
    private static readonly Regex VimeoId = new("^[0-9]{1,15}$", RegexOptions.Compiled);
    private static readonly Regex VimeoHash = new("^[A-Za-z0-9]{6,20}$", RegexOptions.Compiled);
    private static readonly Regex DriveId = new("^[A-Za-z0-9_-]{10,100}$", RegexOptions.Compiled);

    private static readonly HashSet<string> YouTubeHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com", "www.youtube.com", "m.youtube.com",
        "youtube-nocookie.com", "www.youtube-nocookie.com"
    };

    private static readonly HashSet<string> VimeoHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "vimeo.com", "www.vimeo.com", "player.vimeo.com"
    };

    public static ParsedVideo? TryParse(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)
            return null;
        if (!string.IsNullOrEmpty(u.UserInfo)) return null;

        var host = u.Host;
        var segments = u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
            return segments.Length >= 1 ? YouTube(segments[0]) : null;

        if (YouTubeHosts.Contains(host)) return ParseYouTube(u, segments);
        if (VimeoHosts.Contains(host)) return ParseVimeo(u, host, segments);
        if (host.Equals("drive.google.com", StringComparison.OrdinalIgnoreCase)) return ParseDrive(u, segments);

        return null;
    }

    private static ParsedVideo? ParseYouTube(Uri u, string[] segments)
    {
        if (segments.Length == 1 && segments[0] == "watch")
            return YouTube(Query(u, "v"));

        if (segments.Length >= 2 && segments[0] is "embed" or "shorts" or "live")
            return YouTube(segments[1]);

        return null;
    }

    private static ParsedVideo? ParseVimeo(Uri u, string host, string[] segments)
    {
        if (host.Equals("player.vimeo.com", StringComparison.OrdinalIgnoreCase))
            return segments.Length >= 2 && segments[0] == "video"
                ? Vimeo(segments[1], Query(u, "h"))
                : null;

        // vimeo.com/{id} أو vimeo.com/{id}/{hash} للفيديوهات غير المدرجة
        if (segments.Length >= 1)
            return Vimeo(segments[0], segments.Length >= 2 ? segments[1] : Query(u, "h"));

        return null;
    }

    private static ParsedVideo? ParseDrive(Uri u, string[] segments)
    {
        if (segments.Length >= 3 && segments[0] == "file" && segments[1] == "d")
            return Drive(segments[2]);

        if (segments.Length == 1 && segments[0] == "open")
            return Drive(Query(u, "id"));

        return null;
    }

    private static ParsedVideo? YouTube(string? id)
        => id is not null && YouTubeId.IsMatch(id)
            ? new ParsedVideo(VideoProvider.YouTube, id, $"https://www.youtube-nocookie.com/embed/{id}")
            : null;

    private static ParsedVideo? Vimeo(string? id, string? hash)
    {
        if (id is null || !VimeoId.IsMatch(id)) return null;

        var embed = $"https://player.vimeo.com/video/{id}";
        if (hash is not null && VimeoHash.IsMatch(hash)) embed += $"?h={hash}";

        return new ParsedVideo(VideoProvider.Vimeo, id, embed);
    }

    private static ParsedVideo? Drive(string? id)
        => id is not null && DriveId.IsMatch(id)
            ? new ParsedVideo(VideoProvider.GoogleDrive, id, $"https://drive.google.com/file/d/{id}/preview")
            : null;

    private static string? Query(Uri u, string key)
    {
        foreach (var pair in u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 && kv[0] == key) return Uri.UnescapeDataString(kv[1]);
        }
        return null;
    }
}
