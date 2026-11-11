using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Notes;

public class CreateNoteRequest
{
    public int CourseId { get; set; }
    public string? Message { get; set; }
}

public class RejectNoteRequest
{
    public string? Reply { get; set; }
}

/// حقول الفورم عند التسليم (الملفات تأتي منفصلة)
public class DeliverNoteRequest
{
    public string? Reply { get; set; }
}

public class NoteFilter
{
    public NoteStatus? Status { get; set; }
    public int? CourseId { get; set; }
    public int? StudentId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public record NoteUpload(Stream Stream, string FileName, string? ContentType);

public class NoteFileDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = null!;
    public long SizeBytes { get; set; }

    /// للطالب فقط (للمدرس null)
    public string? DownloadUrl { get; set; }
}

/// نسخة الطالب
public class NoteRequestDto
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public string? Message { get; set; }
    public NoteStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? TeacherReply { get; set; }
    public List<NoteFileDto> Files { get; set; } = new();
}

/// نسخة المدرس
public class TeacherNoteDto
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = null!;
    public string? Message { get; set; }
    public NoteStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? TeacherReply { get; set; }
    public int FilesCount { get; set; }
}

public class TeacherNoteDetailsDto : TeacherNoteDto
{
    public List<NoteFileDto> Files { get; set; } = new();
}