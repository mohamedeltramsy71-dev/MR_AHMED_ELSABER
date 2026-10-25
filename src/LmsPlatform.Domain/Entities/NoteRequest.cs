using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Domain.Entities;

public class NoteRequest
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public string? Message { get; set; }
    public NoteStatus Status { get; set; } = NoteStatus.Pending;
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? TeacherReply { get; set; }
    public int? ProcessedByUserId { get; set; }

    public User Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public User? ProcessedByUser { get; set; }
    public ICollection<NoteRequestFile> Files { get; set; } = new List<NoteRequestFile>();
}