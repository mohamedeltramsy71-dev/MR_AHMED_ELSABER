using System.Text.Json;
using System.Threading.Channels;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using LmsPlatform.Infrastructure.Background;

namespace LmsPlatform.Infrastructure.Services;

public class EmailQueue : IEmailQueue
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IAppDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly Channel<EmailJob> _channel;

    public EmailQueue(IAppDbContext db, IDateTimeProvider clock, Channel<EmailJob> channel)
    {
        _db = db;
        _clock = clock;
        _channel = channel;
    }

    public async Task EnqueueAsync(string to, string subject, string bodyHtml,
        IReadOnlyList<EmailAttachmentRef>? attachments = null, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;

        var row = new EmailOutbox
        {
            ToEmail = Truncate(to, 256),
            Subject = Truncate(subject, 300),
            BodyHtml = bodyHtml,
            AttachmentPaths = attachments is { Count: > 0 } ? JsonSerializer.Serialize(attachments, Json) : null,
            Status = EmailStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now
        };

        _db.EmailOutbox.Add(row);
        await _db.SaveChangesAsync(ct);

        // الإشارة اختيارية: لو ضاعت يلتقطه الـ Worker في الدورة الدورية
        _channel.Writer.TryWrite(new EmailJob(row.Id));
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}