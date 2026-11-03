namespace LmsPlatform.Application.DTOs.Email;

/// ActionPath: مسار نسبي في الموقع (/student/chat) أو رابط http/https كامل
public record EmailModel(string Title, string Body, string? ActionPath);

public record RenderedEmail(string Subject, string Html);

/// مرفق مخزَّن (مسار نسبي داخل التخزين الخاص + الاسم الذي يظهر للمستلِم)
public record EmailAttachmentRef(string Path, string Name);

public record EmailAttachment(string FileName, byte[] Content);

public record EmailMessage(string To, string Subject, string HtmlBody, string? TextBody,
    IReadOnlyList<EmailAttachment> Attachments);