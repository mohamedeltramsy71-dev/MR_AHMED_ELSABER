using LmsPlatform.Domain.Enums;

namespace LmsPlatform.Application.DTOs.Notifications;

public class NotificationDto
{
    public long Id { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public string? RelatedEntityType { get; set; }
    public int? RelatedEntityId { get; set; }
    public string? ActionUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UnreadCountsDto
{
    public int Notifications { get; set; }
    public int Messages { get; set; }
}