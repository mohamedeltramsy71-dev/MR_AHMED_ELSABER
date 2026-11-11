using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Interfaces;

public interface ILessonService
{
    Task<LessonDto> CreateAsync(int sectionId, UpsertLessonRequest request, CancellationToken ct = default);
    Task<LessonDto> UpdateAsync(int id, UpsertLessonRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task ReorderAsync(int sectionId, IReadOnlyList<ReorderItem> items, CancellationToken ct = default);
    // UploadFileAsync و GetFileAsync يُضافان مع رفع الملفات (دفعة 4)
}