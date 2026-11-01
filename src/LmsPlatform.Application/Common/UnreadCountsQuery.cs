using LmsPlatform.Application.DTOs.Notifications;
using LmsPlatform.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.Application.Common;

public static class UnreadCountsQuery
{
    /// غير المقروء من الإشعارات والشات (عدّاد المدرس أو الطالب حسب دور المستخدم في كل محادثة)
    public static async Task<UnreadCountsDto> GetAsync(IAppDbContext db, int userId, CancellationToken ct)
    {
        var notifications = await db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, ct);

        var messages = await db.Conversations.AsNoTracking()
            .Where(c => c.TeacherId == userId || c.StudentId == userId)
            .SumAsync(c => c.TeacherId == userId ? c.TeacherUnreadCount : c.StudentUnreadCount, ct);

        return new UnreadCountsDto { Notifications = notifications, Messages = messages };
    }
}