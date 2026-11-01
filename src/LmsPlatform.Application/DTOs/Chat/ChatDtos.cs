namespace LmsPlatform.Application.DTOs.Chat;

public class ConversationDto
{
    public int Id { get; set; }
    public int TeacherId { get; set; }
    public string TeacherName { get; set; } = null!;
    public int StudentId { get; set; }
    public string StudentName { get; set; } = null!;
    public DateTime? LastMessageAt { get; set; }
    public string? LastMessagePreview { get; set; }

    /// غير المقروء بالنسبة للمستخدم الحالي
    public int UnreadCount { get; set; }

    /// هل الطرف الآخر متصل الآن
    public bool IsOnline { get; set; }
}

public class ChatMessageDto
{
    public long Id { get; set; }
    public int ConversationId { get; set; }
    public int SenderId { get; set; }
    public string Content { get; set; } = null!;
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime SentAt { get; set; }
}

public class SendMessageRequest
{
    public string Content { get; set; } = "";
}

public record ChatAttachment(Stream Stream, string FileName, string? ContentType);