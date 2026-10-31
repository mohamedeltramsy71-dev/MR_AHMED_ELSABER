using LmsPlatform.Application.DTOs.Notifications;

namespace LmsPlatform.Application.Interfaces;

/// تنفيذها في طبقة API لأنها تحتاج IHubContext<AppHub>
public interface IRealtimeNotifier
{
    Task PushNotificationAsync(int userId, NotificationDto dto, CancellationToken ct = default);
    Task PushUnreadCountAsync(int userId, UnreadCountsDto counts, CancellationToken ct = default);
    Task PushPresenceAsync(IEnumerable<int> userIds, int userId, bool isOnline, CancellationToken ct = default);
    // دوال الشات (الرسائل، مقروء) تُضاف في الدفعة 6.2
}