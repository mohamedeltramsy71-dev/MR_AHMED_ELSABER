namespace LmsPlatform.Domain.Entities;

public class Conversation
{
    public int Id { get; set; }
    public int TeacherId { get; set; }
    public int StudentId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public string? LastMessagePreview { get; set; }
    public int TeacherUnreadCount { get; set; }
    public int StudentUnreadCount { get; set; }

    public User Teacher { get; set; } = null!;
    public User Student { get; set; } = null!;
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}