using System.Security.Claims;
using LmsPlatform.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace LmsPlatform.API.Hubs;

[Authorize]
public class AppHub : Hub
{
    private readonly IPresenceTracker _presence;
    private readonly IRealtimeNotifier _notifier;
    private readonly IAppDbContext _db;

    public AppHub(IPresenceTracker presence, IRealtimeNotifier notifier, IAppDbContext db)
    {
        _presence = presence;
        _notifier = notifier;
        _db = db;
    }

    public static string GroupName(int userId) => $"user-{userId}";

    private int UserId
        => int.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public override async Task OnConnectedAsync()
    {
        var uid = UserId;
        if (uid == 0)
        {
            Context.Abort();
            return;
        }

        // مجموعة خاصة بالمستخدم لدفع الإشعارات والرسائل إليه
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(uid));

        if (_presence.UserConnected(uid))
            await BroadcastPresenceAsync(uid, true);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var uid = UserId;

        if (uid != 0 && _presence.UserDisconnected(uid))
            await BroadcastPresenceAsync(uid, false);

        await base.OnDisconnectedAsync(exception);
    }

    // الطرف الآخر في كل محادثة يعرف أن المستخدم أصبح متصلًا أو غير متصل
    private async Task BroadcastPresenceAsync(int userId, bool isOnline)
    {
        var partners = await _db.Conversations.AsNoTracking()
            .Where(c => c.TeacherId == userId || c.StudentId == userId)
            .Select(c => c.TeacherId == userId ? c.StudentId : c.TeacherId)
            .ToListAsync();

        if (partners.Count > 0)
            await _notifier.PushPresenceAsync(partners, userId, isOnline);
    }
}