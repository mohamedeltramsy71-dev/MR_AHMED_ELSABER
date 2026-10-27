namespace LmsPlatform.Application.Interfaces;

public enum FileKind
{
    CourseThumbnail,
    Avatar,
    LessonPdf,
    ChatAttachment,
    NoteFile,
    Certificate
}

/// Path: للملفات العامة يبدأ بـ /uploads/ ، وللخاصة مسار نسبي مثل lessons/xxx.pdf
public record StoredFile(string Path, string FileName, string ContentType, long SizeBytes);

public interface IFileStorage
{
    Task<StoredFile> SaveAsync(Stream stream, FileKind kind, string originalName, string? contentType, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string path, CancellationToken ct = default);
    Task DeleteAsync(string path, CancellationToken ct = default);
}