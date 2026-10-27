using System.Text;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Infrastructure.Services;

public class LocalFileStorage : IFileStorage
{
    private const int MB = 1024 * 1024;
    private const string PublicPrefix = "/uploads/";

    private sealed record Rule(string Folder, bool IsPublic, long MaxBytes, string[] Extensions);

    private static readonly string[] Images = { ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly Dictionary<FileKind, Rule> Rules = new()
    {
        [FileKind.CourseThumbnail] = new("courses", true, 2 * MB, Images),
        [FileKind.Avatar] = new("avatars", true, 1 * MB, Images),
        [FileKind.LessonPdf] = new("lessons", false, 20 * MB, new[] { ".pdf" }),
        [FileKind.ChatAttachment] = new("chat", false, 10 * MB, new[] { ".jpg", ".jpeg", ".png", ".webp", ".pdf" }),
        [FileKind.NoteFile] = new("notes", false, 25 * MB, new[] { ".pdf", ".docx", ".pptx", ".zip", ".jpg", ".jpeg", ".png" }),
        [FileKind.Certificate] = new("certificates", false, 5 * MB, new[] { ".pdf" })
    };

    private static readonly Dictionary<string, string[]> ContentTypes = new()
    {
        [".jpg"] = new[] { "image/jpeg" },
        [".jpeg"] = new[] { "image/jpeg" },
        [".png"] = new[] { "image/png" },
        [".webp"] = new[] { "image/webp" },
        [".pdf"] = new[] { "application/pdf" },
        [".docx"] = new[] { "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "application/octet-stream" },
        [".pptx"] = new[] { "application/vnd.openxmlformats-officedocument.presentationml.presentation", "application/octet-stream" },
        [".zip"] = new[] { "application/zip", "application/x-zip-compressed", "application/octet-stream" }
    };

    private readonly IHostEnvironment _env;
    private readonly StorageOptions _opt;

    public LocalFileStorage(IHostEnvironment env, IOptions<StorageOptions> opt)
    {
        _env = env;
        _opt = opt.Value;
    }

    public async Task<StoredFile> SaveAsync(Stream stream, FileKind kind, string originalName,
        string? contentType, CancellationToken ct = default)
    {
        var rule = Rules[kind];
        var ext = Path.GetExtension(originalName ?? "").ToLowerInvariant();

        if (!rule.Extensions.Contains(ext))
            throw new AppException(ErrorCodes.FileTypeNotAllowed, "نوع الملف غير مسموح", 415);

        var mime = (contentType ?? "").Split(';')[0].Trim();
        if (!string.IsNullOrEmpty(mime) &&
            !ContentTypes[ext].Contains(mime, StringComparer.OrdinalIgnoreCase))
            throw new AppException(ErrorCodes.FileTypeNotAllowed, "نوع الملف غير مسموح", 415);

        var baseDir = FullPath(rule.IsPublic ? _opt.PublicRoot : _opt.PrivateRoot);
        var folder = Path.Combine(baseDir, rule.Folder);
        Directory.CreateDirectory(folder);

        var name = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, name);
        long total = 0;

        try
        {
            await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write,
                             FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(buffer, ct)) > 0)
                {
                    total += read;
                    if (total > rule.MaxBytes)
                        throw new AppException(ErrorCodes.FileTooLarge,
                            $"حجم الملف أكبر من المسموح ({rule.MaxBytes / MB} MB)", 413);

                    await fs.WriteAsync(buffer.AsMemory(0, read), ct);
                }
            }

            if (total == 0)
                throw new ValidationFailedException("file", "الملف فارغ");

            var header = new byte[16];
            int n;
            await using (var check = File.OpenRead(fullPath))
                n = await check.ReadAsync(header.AsMemory(0, header.Length), ct);

            if (!MatchesSignature(ext, header.AsSpan(0, n).ToArray()))
                throw new AppException(ErrorCodes.FileTypeNotAllowed, "محتوى الملف لا يطابق امتداده", 415);
        }
        catch
        {
            TryDelete(fullPath);
            throw;
        }

        var path = rule.IsPublic ? $"{PublicPrefix}{rule.Folder}/{name}" : $"{rule.Folder}/{name}";
        return new StoredFile(path, name, ContentTypes[ext][0], total);
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken ct = default)
    {
        var full = Resolve(path);
        if (!File.Exists(full)) throw new NotFoundException("الملف غير موجود");

        Stream stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string path, CancellationToken ct = default)
    {
        TryDelete(Resolve(path));
        return Task.CompletedTask;
    }

    // ---------- Helpers ----------

    private string FullPath(string root) => Path.GetFullPath(Path.Combine(_env.ContentRootPath, root));

    // يمنع الخروج من مجلد التخزين (Path Traversal)
    private string Resolve(string path)
    {
        string baseDir, relative;

        if (path.StartsWith(PublicPrefix, StringComparison.OrdinalIgnoreCase))
        {
            baseDir = FullPath(_opt.PublicRoot);
            relative = path[PublicPrefix.Length..];
        }
        else
        {
            baseDir = FullPath(_opt.PrivateRoot);
            relative = path;
        }

        var full = Path.GetFullPath(Path.Combine(baseDir, relative.TrimStart('/', '\\')));
        var prefix = baseDir.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new NotFoundException("الملف غير موجود");

        return full;
    }

    private static void TryDelete(string fullPath)
    {
        try { if (File.Exists(fullPath)) File.Delete(fullPath); }
        catch { /* تنظيف فقط */ }
    }

    private static bool MatchesSignature(string ext, byte[] h) => ext switch
    {
        ".jpg" or ".jpeg" => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
        ".png" => h.Length >= 8 && h.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        ".webp" => h.Length >= 12 && Encoding.ASCII.GetString(h, 0, 4) == "RIFF" && Encoding.ASCII.GetString(h, 8, 4) == "WEBP",
        ".pdf" => h.Length >= 5 && Encoding.ASCII.GetString(h, 0, 5) == "%PDF-",
        ".docx" or ".pptx" or ".zip" => h.Length >= 4 && h[0] == 0x50 && h[1] == 0x4B && (h[2] == 3 || h[2] == 5) && (h[3] == 4 || h[3] == 6),
        _ => false
    };
}