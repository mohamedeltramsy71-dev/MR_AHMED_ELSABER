using LmsPlatform.Application.DTOs.Email;

namespace LmsPlatform.Application.Interfaces;

public interface IEmailQueue
{
    /// يكتب صفًّا في EmailOutbox ثم يوقظ الـ Worker. لا يرسل داخل الـ Request
    Task EnqueueAsync(string to, string subject, string bodyHtml,
        IReadOnlyList<EmailAttachmentRef>? attachments = null, CancellationToken ct = default);
}