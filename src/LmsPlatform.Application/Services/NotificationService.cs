using System.Linq.Expressions;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.DTOs.Notifications;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LmsPlatform.Application.Services;

public class NotificationService : INotificationService
{
    private static readonly Expression<Func<Notification, NotificationDto>> Map = n => new NotificationDto
    {
        Id = n.Id,
        Type = n.Type,
        Title = n.Title,
        Body = n.Body,
        RelatedEntityType = n.RelatedEntityType,
        RelatedEntityId = n.RelatedEntityId,
        ActionUrl = n.ActionUrl,
        IsRead = n.IsRead,
        CreatedAt = n.CreatedAt
    };

    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IDateTimeProvider _clock;
    private readonly IRealtimeNotifier _realtime;
    private readonly IEmailQueue _email;
    private readonly IEmailTemplateRenderer _templates;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IAppDbContext db, ICurrentUser current, IDateTimeProvider clock,
        IRealtimeNotifier realtime, IEmailQueue email, IEmailTemplateRenderer templates,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _realtime = realtime;
        _email = email;
        _templates = templates;
        _logger = logger;
    }

    public async Task NotifyAsync(int userId, NotificationType type, string title, string body,
        string? relatedEntityType = null, int? relatedEntityId = null, string? actionUrl = null,
        bool sendEmail = false, string? emailTemplate = null, CancellationToken ct = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            Type = type,
            Title = Truncate(title, 200),
            Body = Truncate(body, 500),
            RelatedEntityType = relatedEntityType is null ? null : Truncate(relatedEntityType, 50),
            RelatedEntityId = relatedEntityId,
            ActionUrl = actionUrl is null ? null : Truncate(actionUrl, 300),
            CreatedAt = _clock.UtcNow
        };

        _db.Notifications.Add(notification);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _db.Notifications.Remove(notification); // يفصله عن الـ Tracker حتى لا يتكرر فشله
            _logger.LogError(ex, "Failed to save notification for user {UserId}", userId);
            return;
        }

        try
        {
            await _realtime.PushNotificationAsync(userId, ToDto(notification), ct);
            await _realtime.PushUnreadCountAsync(userId, await CountsAsync(userId, ct), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to push notification {Id} to user {UserId}", notification.Id, userId);
        }

        if (sendEmail)
            await QueueEmailSafeAsync(userId, notification.Title, notification.Body, notification.ActionUrl,
                emailTemplate, ct);
    }

    public async Task<PagedResult<NotificationDto>> ListAsync(bool unreadOnly, int page, int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var uid = _current.UserId;

        var q = _db.Notifications.AsNoTracking().Where(n => n.UserId == uid);
        if (unreadOnly) q = q.Where(n => !n.IsRead);

        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(Map)
            .ToListAsync(ct);

        return new PagedResult<NotificationDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken ct = default)
    {
        var uid = _current.UserId;
        return await _db.Notifications.AsNoTracking().CountAsync(n => n.UserId == uid && !n.IsRead, ct);
    }

    public async Task MarkReadAsync(long id, CancellationToken ct = default)
    {
        var uid = _current.UserId;

        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid, ct)
            ?? throw new NotFoundException("الإشعار غير موجود");

        if (!n.IsRead)
        {
            n.IsRead = true;
            n.ReadAt = _clock.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        await PushCountsSafeAsync(uid, ct);
    }

    public async Task MarkAllReadAsync(CancellationToken ct = default)
    {
        var uid = _current.UserId;
        var now = _clock.UtcNow;

        var unread = await _db.Notifications.Where(n => n.UserId == uid && !n.IsRead).ToListAsync(ct);
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = now;
        }

        if (unread.Count > 0) await _db.SaveChangesAsync(ct);

        await PushCountsSafeAsync(uid, ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        var uid = _current.UserId;

        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == uid, ct)
            ?? throw new NotFoundException("الإشعار غير موجود");

        _db.Notifications.Remove(n);
        await _db.SaveChangesAsync(ct);

        await PushCountsSafeAsync(uid, ct);
    }

    // ---------- Helpers ----------

    // الإيميل best-effort: فشله لا يكسر العملية الأصلية ولا الإشعار
    private async Task QueueEmailSafeAsync(int userId, string title, string body, string? actionUrl,
        string? template, CancellationToken ct)
    {
        try
        {
            var email = await _db.Users.AsNoTracking()
                .Where(u => u.Id == userId && u.IsActive)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);

            if (string.IsNullOrWhiteSpace(email)) return;

            var rendered = _templates.Render(template, new EmailModel(title, body, actionUrl));
            await _email.EnqueueAsync(email, rendered.Subject, rendered.Html, null, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to queue email for user {UserId}", userId);
        }
    }

    /// يحدّث شارات كل تبويبات المستخدم المفتوحة
    private async Task PushCountsSafeAsync(int userId, CancellationToken ct)
    {
        try
        {
            await _realtime.PushUnreadCountAsync(userId, await CountsAsync(userId, ct), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to push unread counts to user {UserId}", userId);
        }
    }

    private Task<UnreadCountsDto> CountsAsync(int userId, CancellationToken ct)
        => UnreadCountsQuery.GetAsync(_db, userId, ct);

    private static NotificationDto ToDto(Notification n) => Map.Compile()(n);

    private static string Truncate(string? s, int max)
    {
        s ??= string.Empty;
        return s.Length <= max ? s : s[..max];
    }
}