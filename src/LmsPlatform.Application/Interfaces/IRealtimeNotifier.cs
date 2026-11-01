using LmsPlatform.Application.DTOs.Chat;
using LmsPlatform.Application.DTOs.Notifications;

namespace LmsPlatform.Application.Interfaces;

/// تنفيذها في طبقة API لأنها تحتاج IHubContext<AppHub>
public interface IRealtimeNotifier
{
    Task PushNotificationAsync(int userId, NotificationDto dto, CancellationToken ct = default);
    Task PushUnreadCountAsync(int userId, UnreadCountsDto counts, CancellationToken ct = default);
    Task PushPresenceAsync(IEnumerable<int> userIds, int userId, bool isOnline, CancellationToken ct = default);

    Task PushMessageAsync(int userId, ChatMessageDto message, CancellationToken ct = default);
    Task PushMessagesReadAsync(int userId, int conversationId, DateTime readAt, CancellationToken ct = default);
    Task PushTypingAsync(int userId, int conversationId, bool isTyping, CancellationToken ct = default);
}