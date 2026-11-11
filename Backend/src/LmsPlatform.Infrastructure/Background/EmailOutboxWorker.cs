using System.Text.Json;
using System.Threading.Channels;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using LmsPlatform.Domain.Entities;
using LmsPlatform.Domain.Enums;
using LmsPlatform.Infrastructure.Persistence;
using LmsPlatform.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LmsPlatform.Infrastructure.Background;

public record EmailJob(long Id);

public class EmailOutboxWorker : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 10;

    private readonly IServiceScopeFactory _scopes;
    private readonly Channel<EmailJob> _channel;
    private readonly IEmailSender _sender;
    private readonly IFileStorage _storage;
    private readonly IDateTimeProvider _clock;
    private readonly EmailOptions _opt;
    private readonly ILogger<EmailOutboxWorker> _logger;

    public EmailOutboxWorker(IServiceScopeFactory scopes, Channel<EmailJob> channel, IEmailSender sender,
        IFileStorage storage, IDateTimeProvider clock, IOptions<EmailOptions> opt,
        ILogger<EmailOutboxWorker> logger)
    {
        _scopes = scopes;
        _channel = channel;
        _sender = sender;
        _storage = storage;
        _clock = clock;
        _opt = opt.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        // الصفوف المعلّقة من قبل إعادة التشغيل تُرسَل فور الإقلاع
        await SafeProcessAsync(stop);

        while (!stop.IsCancellationRequested)
        {
            try
            {
                // ننتظر إشارة جديدة أو نستيقظ دوريًا لالتقاط المحاولات المؤجَّلة
                using var wake = CancellationTokenSource.CreateLinkedTokenSource(stop);
                wake.CancelAfter(PollInterval);

                try
                {
                    await _channel.Reader.WaitToReadAsync(wake.Token);
                    while (_channel.Reader.TryRead(out _)) { }
                }
                catch (OperationCanceledException) when (!stop.IsCancellationRequested) { }

                await SafeProcessAsync(stop);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task SafeProcessAsync(CancellationToken ct)
    {
        try
        {
            await ProcessDueAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email outbox processing failed");

            try { await Task.Delay(TimeSpan.FromSeconds(5), ct); }
            catch (OperationCanceledException) { }
        }
    }

    private async Task ProcessDueAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        while (!ct.IsCancellationRequested)
        {
            var now = _clock.UtcNow;

            var batch = await db.EmailOutbox
                .Where(e => e.Status == EmailStatus.Pending && (e.NextAttemptAt == null || e.NextAttemptAt <= now))
                .OrderBy(e => e.Id)
                .Take(BatchSize)
                .ToListAsync(ct);

            if (batch.Count == 0) break;

            foreach (var email in batch)
            {
                await SendOneAsync(email, ct);
                await db.SaveChangesAsync(ct);
            }
        }
    }

    private async Task SendOneAsync(EmailOutbox email, CancellationToken ct)
    {
        var now = _clock.UtcNow;

        try
        {
            var attachments = await LoadAttachmentsAsync(email.AttachmentPaths, ct);

            await _sender.SendAsync(
                new EmailMessage(email.ToEmail, email.Subject, email.BodyHtml, null, attachments), ct);

            email.Status = EmailStatus.Sent;
            email.SentAt = now;
            email.LastError = null;
            email.NextAttemptAt = null;
        }
        catch (EmailNotConfiguredException)
        {
            // لا فائدة من إعادة المحاولة قبل ضبط SMTP
            email.Status = EmailStatus.Failed;
            email.Attempts++;
            email.LastError = "SMTP غير مُعدّ";
            email.NextAttemptAt = null;

            _logger.LogWarning("Email {Id} marked as failed: SMTP is not configured", email.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            email.Attempts++;
            email.LastError = Truncate(ex.Message, 1000);

            if (EmailRetryPolicy.IsExhausted(email.Attempts, _opt.MaxAttempts))
            {
                email.Status = EmailStatus.Failed;
                email.NextAttemptAt = null;
                _logger.LogError(ex, "Email {Id} failed permanently after {Attempts} attempts", email.Id, email.Attempts);
            }
            else
            {
                email.NextAttemptAt = now + EmailRetryPolicy.Delay(email.Attempts);
                _logger.LogWarning(ex, "Email {Id} failed (attempt {Attempts}), retrying at {Next}",
                    email.Id, email.Attempts, email.NextAttemptAt);
            }
        }
    }

    private async Task<IReadOnlyList<EmailAttachment>> LoadAttachmentsAsync(string? json, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<EmailAttachment>();

        var refs = JsonSerializer.Deserialize<List<EmailAttachmentRef>>(json, Json)
                   ?? new List<EmailAttachmentRef>();

        var result = new List<EmailAttachment>(refs.Count);
        foreach (var r in refs)
        {
            await using var stream = await _storage.OpenReadAsync(r.Path, ct);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms, ct);
            result.Add(new EmailAttachment(r.Name, ms.ToArray()));
        }

        return result;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}