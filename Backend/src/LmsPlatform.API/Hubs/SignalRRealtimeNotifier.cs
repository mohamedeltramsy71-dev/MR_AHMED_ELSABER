using LmsPlatform.Application.DTOs.Chat;
using LmsPlatform.Application.DTOs.Notifications;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace LmsPlatform.API.Hubs;

public class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<AppHub> _hub;

    public SignalRRealtimeNotifier(IHubContext<AppHub> hub) => _hub = hub;

    private IClientProxy User(int userId) => _hub.Clients.Group(AppHub.GroupName(userId));

    public Task PushNotificationAsync(int userId, NotificationDto dto, CancellationToken ct = default)
        => User(userId).SendAsync("ReceiveNotification", dto, ct);

    public Task PushUnreadCountAsync(int userId, UnreadCountsDto counts, CancellationToken ct = default)
        => User(userId).SendAsync("UnreadCountChanged", counts.Notifications, counts.Messages, ct);

    public Task PushPresenceAsync(IEnumerable<int> userIds, int userId, bool isOnline, CancellationToken ct = default)
    {
        var groups = userIds.Distinct().Select(AppHub.GroupName).ToList();
        return groups.Count == 0
            ? Task.CompletedTask
            : _hub.Clients.Groups(groups).SendAsync("PresenceChanged", userId, isOnline, ct);
    }

    public Task PushMessageAsync(int userId, ChatMessageDto message, CancellationToken ct = default)
        => User(userId).SendAsync("ReceiveMessage", message, ct);

    public Task PushMessagesReadAsync(int userId, int conversationId, DateTime readAt, CancellationToken ct = default)
        => User(userId).SendAsync("MessagesRead", conversationId, readAt, ct);

    public Task PushTypingAsync(int userId, int conversationId, bool isTyping, CancellationToken ct = default)
        => User(userId).SendAsync("UserTyping", conversationId, isTyping, ct);
}