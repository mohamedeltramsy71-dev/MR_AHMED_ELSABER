using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Notifications;
using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.Interfaces;

public interface INotificationService
{
    /// ينشئ إشعارًا لأي مستخدم ويدفعه لحظيًا. بدون رمي استثناءات: الفشل يُسجَّل فقط
    Task NotifyAsync(int userId, NotificationType type, string title, string body,
        string? relatedEntityType = null, int? relatedEntityId = null, string? actionUrl = null,
        bool sendEmail = false, string? emailTemplate = null, CancellationToken ct = default);

    Task<PagedResult<NotificationDto>> ListAsync(bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task MarkReadAsync(long id, CancellationToken ct = default);
    Task MarkAllReadAsync(CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
}