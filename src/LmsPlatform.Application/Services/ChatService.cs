using LmsPlatform.Application.Common;
using LmsPlatform.Application.Common.Exceptions;
using LmsPlatform.Application.DTOs.Chat;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Application.Services;

public class ChatService : IChatService
{
    private readonly IAppDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly IFileStorage _storage;
    private readonly IRealtimeNotifier _realtime;
    private readonly INotificationService _notifications;
    private readonly IPresenceTracker _presence;
    private readonly EmailThrottle _emailThrottle;
    private readonly ILogger<ChatService> _logger;

    public ChatService(IAppDbContext db, IDateTimeProvider clock, IFileStorage storage,
        IRealtimeNotifier realtime, INotificationService notifications, IPresenceTracker presence,
        IMemoryCache cache, IOptions<EmailOptions> email, ILogger<ChatService> logger)
    {
        _db = db;
        _clock = clock;
        _storage = storage;
        _realtime = realtime;
        _notifications = notifications;
        _presence = presence;
        _logger = logger;
        _emailThrottle = new EmailThrottle(cache,
            TimeSpan.FromMinutes(Math.Max(1, email.Value.ChatEmailThrottleMinutes)));
    }

    // ---------- المحادثات ----------

    public async Task<IReadOnlyList<ConversationDto>> GetConversationsAsync(int teacherId, CancellationToken ct = default)
    {
        var rows = await _db.Conversations.AsNoTracking()
            .Where(c => c.TeacherId == teacherId)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.TeacherId,
                TeacherName = c.Teacher.FullName,
                c.StudentId,
                StudentName = c.Student.FullName,
                c.LastMessageAt,
                c.LastMessagePreview,
                c.TeacherUnreadCount
            })
            .ToListAsync(ct);

        return rows.Select(r => new ConversationDto
        {
            Id = r.Id,
            TeacherId = r.TeacherId,
            TeacherName = r.TeacherName,
            StudentId = r.StudentId,
            StudentName = r.StudentName,
            LastMessageAt = r.LastMessageAt,
            LastMessagePreview = r.LastMessagePreview,
            UnreadCount = r.TeacherUnreadCount,
            IsOnline = _presence.IsOnline(r.StudentId)
        }).ToList();
    }

    public async Task<ConversationDto> StartWithAsync(int teacherId, int studentId, CancellationToken ct = default)
    {
        var studentExists = await _db.Users.AnyAsync(u => u.Id == studentId && u.Role == UserRole.Student, ct);
        if (!studentExists) throw new NotFoundException("الطالب غير موجود");

        var id = await GetOrCreateConversationIdAsync(teacherId, studentId, ct);
        return await BuildConversationAsync(teacherId, id, ct);
    }

    public async Task<ConversationDto> GetMyConversationAsync(int studentId, CancellationToken ct = default)
    {
        // مدرس واحد للمنصة
        var teacherId = await _db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Teacher && u.IsActive)
            .OrderBy(u => u.Id)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("لا يوجد مدرس متاح");

        var id = await GetOrCreateConversationIdAsync(teacherId, studentId, ct);
        return await BuildConversationAsync(studentId, id, ct);
    }

    // ---------- الرسائل ----------

    public async Task<IReadOnlyList<ChatMessageDto>> GetMessagesAsync(int userId, int conversationId,
        long? beforeId, int take, CancellationToken ct = default)
    {
        await GetParticipantConversationAsync(userId, conversationId, track: false, ct);

        take = Math.Clamp(take, 1, 100);

        var q = _db.ChatMessages.AsNoTracking().Where(m => m.ConversationId == conversationId);
        if (beforeId.HasValue) q = q.Where(m => m.Id < beforeId.Value);

        var page = await q.OrderByDescending(m => m.Id).Take(take).ToListAsync(ct);
        page.Reverse(); // الأقدم أولًا للعرض

        return page.Select(ToDto).ToList();
    }

    public async Task<ChatMessageDto> SendAsync(int userId, int conversationId, string? content,
        ChatAttachment? attachment, CancellationToken ct = default)
    {
        var text = (content ?? string.Empty).Trim();

        if (text.Length > ChatRules.MaxContentLength)
            throw new ValidationFailedException("content", "الرسالة أطول من المسموح (4000 حرف)");

        if (text.Length == 0 && attachment is null)
            throw new ValidationFailedException("content", "الرسالة فارغة");

        var sender = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.IsActive, u.FullName })
            .FirstOrDefaultAsync(ct)
            ?? throw new ForbiddenException();

        if (!sender.IsActive) throw new ForbiddenException(ErrorCodes.AccountDisabled, "الحساب معطّل");

        var conversation = await GetParticipantConversationAsync(userId, conversationId, track: true, ct);
        var senderIsTeacher = conversation.TeacherId == userId;
        var recipientId = senderIsTeacher ? conversation.StudentId : conversation.TeacherId;

        string? storedPath = null;
        string? fileName = null;

        if (attachment is not null)
        {
            var stored = await _storage.SaveAsync(attachment.Stream, FileKind.ChatAttachment,
                attachment.FileName, attachment.ContentType, ct);

            storedPath = stored.Path;
            fileName = CleanFileName(attachment.FileName);
        }

        var now = _clock.UtcNow;

        var message = new ChatMessage
        {
            ConversationId = conversation.Id,
            SenderId = userId,
            Content = text,
            AttachmentUrl = storedPath,
            AttachmentName = fileName,
            SentAt = now
        };
        _db.ChatMessages.Add(message);

        conversation.LastMessageAt = now;
        conversation.LastMessagePreview = ChatRules.Preview(text, fileName);
        if (senderIsTeacher) conversation.StudentUnreadCount++;
        else conversation.TeacherUnreadCount++;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            if (storedPath is not null) await _storage.DeleteAsync(storedPath, CancellationToken.None);
            throw;
        }

        var dto = ToDto(message);

        try
        {
            await _realtime.PushMessageAsync(recipientId, dto, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to push chat message {Id} to user {UserId}", message.Id, recipientId);
        }

        // إشعار الموقع دائمًا، والإيميل (مرحلة 7) لو المستقبِل غير متصل وخارج نافذة الـ Throttling
        var sendEmail = !_presence.IsOnline(recipientId)
                        && _emailThrottle.TryAcquire($"chat-email:{conversation.Id}:{recipientId}", now);

        await _notifications.NotifyAsync(
            recipientId,
            NotificationType.ChatMessage,
            senderIsTeacher ? "رد جديد من المدرس" : $"رسالة جديدة من {sender.FullName}",
            conversation.LastMessagePreview ?? string.Empty,
            "Conversation", conversation.Id,
            senderIsTeacher ? "/student/chat" : $"/teacher/chat?student={conversation.StudentId}",
            sendEmail,
            senderIsTeacher ? "ChatToStudent" : "ChatToTeacher",
            ct);

        return dto;
    }

    public async Task MarkReadAsync(int userId, int conversationId, CancellationToken ct = default)
    {
        var conversation = await GetParticipantConversationAsync(userId, conversationId, track: true, ct);

        var isTeacher = conversation.TeacherId == userId;
        var otherId = isTeacher ? conversation.StudentId : conversation.TeacherId;
        var now = _clock.UtcNow;

        var unread = await _db.ChatMessages
            .Where(m => m.ConversationId == conversation.Id && m.SenderId != userId && !m.IsRead)
            .ToListAsync(ct);

        foreach (var m in unread)
        {
            m.IsRead = true;
            m.ReadAt = now;
        }

        var hadCounter = isTeacher ? conversation.TeacherUnreadCount : conversation.StudentUnreadCount;
        if (isTeacher) conversation.TeacherUnreadCount = 0;
        else conversation.StudentUnreadCount = 0;

        if (unread.Count > 0 || hadCounter != 0)
            await _db.SaveChangesAsync(ct);

        try
        {
            // المرسِل يرى علامة "مقروء"، وتبويبات القارئ الأخرى تُحدَّث شاراتها
            if (unread.Count > 0)
                await _realtime.PushMessagesReadAsync(otherId, conversation.Id, now, ct);

            await _realtime.PushUnreadCountAsync(userId, await UnreadCountsQuery.GetAsync(_db, userId, ct), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to push read state for conversation {Id}", conversation.Id);
        }
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default)
        => (await UnreadCountsQuery.GetAsync(_db, userId, ct)).Messages;

    public async Task<DownloadedFile> GetAttachmentAsync(int userId, long messageId, CancellationToken ct = default)
    {
        var m = await _db.ChatMessages.AsNoTracking()
            .Where(x => x.Id == messageId)
            .Select(x => new
            {
                x.AttachmentUrl,
                x.AttachmentName,
                x.Conversation.TeacherId,
                x.Conversation.StudentId
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("المرفق غير موجود");

        // لطرفي المحادثة فقط
        if (m.TeacherId != userId && m.StudentId != userId) throw new ForbiddenException();

        if (string.IsNullOrEmpty(m.AttachmentUrl)) throw new NotFoundException("المرفق غير موجود");

        var stream = await _storage.OpenReadAsync(m.AttachmentUrl, ct);
        return new DownloadedFile(stream, ContentTypeFor(m.AttachmentUrl),
            m.AttachmentName ?? Path.GetFileName(m.AttachmentUrl));
    }

    public async Task<int> GetOtherPartyIdAsync(int userId, int conversationId, CancellationToken ct = default)
    {
        var c = await GetParticipantConversationAsync(userId, conversationId, track: false, ct);
        return c.TeacherId == userId ? c.StudentId : c.TeacherId;
    }

    // ---------- Helpers ----------

    private async Task<Conversation> GetParticipantConversationAsync(int userId, int conversationId,
        bool track, CancellationToken ct)
    {
        IQueryable<Conversation> q = track ? _db.Conversations : _db.Conversations.AsNoTracking();

        var c = await q.FirstOrDefaultAsync(x => x.Id == conversationId, ct)
            ?? throw new NotFoundException("المحادثة غير موجودة");

        if (c.TeacherId != userId && c.StudentId != userId) throw new ForbiddenException();
        return c;
    }

    private async Task<int> GetOrCreateConversationIdAsync(int teacherId, int studentId, CancellationToken ct)
    {
        var existing = await FindConversationIdAsync(teacherId, studentId, ct);
        if (existing.HasValue) return existing.Value;

        var conversation = new Conversation
        {
            TeacherId = teacherId,
            StudentId = studentId,
            CreatedAt = _clock.UtcNow
        };
        _db.Conversations.Add(conversation);

        try
        {
            await _db.SaveChangesAsync(ct);
            return conversation.Id;
        }
        catch (DbUpdateException)
        {
            // سباق: الفهرس الفريد (TeacherId, StudentId) يمنع المحادثة المكررة
            _db.Conversations.Remove(conversation);

            var again = await FindConversationIdAsync(teacherId, studentId, ct);
            if (again.HasValue) return again.Value;
            throw;
        }
    }

    private async Task<int?> FindConversationIdAsync(int teacherId, int studentId, CancellationToken ct)
        => await _db.Conversations.AsNoTracking()
            .Where(c => c.TeacherId == teacherId && c.StudentId == studentId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);

    private async Task<ConversationDto> BuildConversationAsync(int userId, int conversationId, CancellationToken ct)
    {
        var r = await _db.Conversations.AsNoTracking()
            .Where(c => c.Id == conversationId)
            .Select(c => new
            {
                c.Id,
                c.TeacherId,
                TeacherName = c.Teacher.FullName,
                c.StudentId,
                StudentName = c.Student.FullName,
                c.LastMessageAt,
                c.LastMessagePreview,
                c.TeacherUnreadCount,
                c.StudentUnreadCount
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("المحادثة غير موجودة");

        if (r.TeacherId != userId && r.StudentId != userId) throw new ForbiddenException();

        var isTeacher = r.TeacherId == userId;

        return new ConversationDto
        {
            Id = r.Id,
            TeacherId = r.TeacherId,
            TeacherName = r.TeacherName,
            StudentId = r.StudentId,
            StudentName = r.StudentName,
            LastMessageAt = r.LastMessageAt,
            LastMessagePreview = r.LastMessagePreview,
            UnreadCount = isTeacher ? r.TeacherUnreadCount : r.StudentUnreadCount,
            IsOnline = _presence.IsOnline(isTeacher ? r.StudentId : r.TeacherId)
        };
    }

    // مسار المرفق الخاص لا يُكشف؛ نعرض رابط الـ Endpoint بدله
    private static ChatMessageDto ToDto(ChatMessage m) => new()
    {
        Id = m.Id,
        ConversationId = m.ConversationId,
        SenderId = m.SenderId,
        Content = m.Content,
        AttachmentUrl = m.AttachmentUrl is null ? null : $"/api/chat/attachments/{m.Id}",
        AttachmentName = m.AttachmentName,
        IsRead = m.IsRead,
        ReadAt = m.ReadAt,
        SentAt = m.SentAt
    };

    private static string CleanFileName(string? name)
    {
        var n = Path.GetFileName(name ?? string.Empty).Trim();
        if (n.Length == 0) return "file";
        return n.Length <= 260 ? n : n[^260..];
    }

    private static string ContentTypeFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        _ => "application/octet-stream"
    };
}