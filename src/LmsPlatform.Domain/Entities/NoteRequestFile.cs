namespace LmsPlatform.Domain.Entities;

public class NoteRequestFile
{
    public int Id { get; set; }
    public int NoteRequestId { get; set; }
    public string FileName { get; set; } = null!;
    public string FilePath { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }

    public NoteRequest NoteRequest { get; set; } = null!;
}