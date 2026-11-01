using System.Security.Claims;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Chat;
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
    private readonly IChatService _chat;
    private readonly IAppDbContext _db;

    public AppHub(IPresenceTracker presence, IRealtimeNotifier notifier, IChatService chat, IAppDbContext db)
    {
        _presence = presence;
        _notifier = notifier;
        _chat = chat;
        _db = db;
    }

    public static string GroupName(int userId) => $"user-{userId}";

    private int UserId
        => int.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    // ---------- الاتصال ----------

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

    // ---------- الدوال التي يستدعيها العميل ----------

    /// يحفظ الرسالة، يحدّث العدّادات، يدفعها للطرف الآخر، وينشئ إشعارًا. يرجّع الرسالة للمرسِل
    public Task<ChatMessageDto> SendMessage(int conversationId, string content)
        => RunAsync(() => _chat.SendAsync(UserId, conversationId, content, null));

    /// يعلّم رسائل المحادثة مقروءة ويبلّغ المرسِل
    public Task MarkAsRead(int conversationId)
        => RunAsync(async () =>
        {
            await _chat.MarkReadAsync(UserId, conversationId);
            return true;
        });

    /// مؤشر "يكتب الآن" للطرف الآخر (لا يُحفظ في الداتابيز)
    public Task Typing(int conversationId, bool isTyping)
        => RunAsync(async () =>
        {
            var otherId = await _chat.GetOtherPartyIdAsync(UserId, conversationId);
            await _notifier.PushTypingAsync(otherId, conversationId, isTyping);
            return true;
        });

    // ---------- Helpers ----------

    // أخطاء التطبيق تصل العميل بكودها (مثل FORBIDDEN: ...) بدل رسالة عامة
    private static async Task<T> RunAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (AppException ex)
        {
            throw new HubException($"{ex.Code}: {ex.Message}");
        }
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