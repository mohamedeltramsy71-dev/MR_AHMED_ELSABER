using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Chat;

namespace LmsPlatform.Application.Interfaces;

/// كل الدوال تأخذ userId صراحةً (لأن الـ Hub لا يعتمد على HttpContext)
public interface IChatService
{
    Task<IReadOnlyList<ConversationDto>> GetConversationsAsync(int teacherId, CancellationToken ct = default);
    Task<ConversationDto> StartWithAsync(int teacherId, int studentId, CancellationToken ct = default);
    Task<ConversationDto> GetMyConversationAsync(int studentId, CancellationToken ct = default);

    Task<IReadOnlyList<ChatMessageDto>> GetMessagesAsync(int userId, int conversationId, long? beforeId, int take,
        CancellationToken ct = default);

    Task<ChatMessageDto> SendAsync(int userId, int conversationId, string? content, ChatAttachment? attachment,
        CancellationToken ct = default);

    Task MarkReadAsync(int userId, int conversationId, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default);
    Task<DownloadedFile> GetAttachmentAsync(int userId, long messageId, CancellationToken ct = default);

    /// الطرف الآخر في المحادثة (للتحقق من العضوية قبل إرسال مؤشر الكتابة)
    Task<int> GetOtherPartyIdAsync(int userId, int conversationId, CancellationToken ct = default);
}