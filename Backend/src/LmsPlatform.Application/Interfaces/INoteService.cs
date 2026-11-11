using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Notes;

namespace LmsPlatform.Application.Interfaces;

public interface INoteService
{
    // الطالب
    Task<NoteRequestDto> RequestAsync(CreateNoteRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<NoteRequestDto>> GetMineAsync(CancellationToken ct = default);
    Task<DownloadedFile> GetFileAsync(int fileId, CancellationToken ct = default);

    // المدرس
    Task<PagedResult<TeacherNoteDto>> SearchAsync(NoteFilter filter, CancellationToken ct = default);
    Task<TeacherNoteDetailsDto> GetAsync(int id, CancellationToken ct = default);
    Task<TeacherNoteDetailsDto> DeliverAsync(int id, IReadOnlyList<NoteUpload> files, string? reply, CancellationToken ct = default);
    Task<TeacherNoteDetailsDto> RejectAsync(int id, string? reply, CancellationToken ct = default);
}