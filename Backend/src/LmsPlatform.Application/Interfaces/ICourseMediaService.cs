using LmsPlatform.Application.Common;

namespace LmsPlatform.Application.Interfaces;

public interface ICourseMediaService
{
    Task<string> SetThumbnailAsync(int courseId, Stream file, string fileName, string? contentType, CancellationToken ct = default);
    Task UploadLessonFileAsync(int lessonId, Stream file, string fileName, string? contentType, CancellationToken ct = default);
    Task<DownloadedFile> GetLessonFileAsync(int lessonId, bool forStudent, CancellationToken ct = default);
}