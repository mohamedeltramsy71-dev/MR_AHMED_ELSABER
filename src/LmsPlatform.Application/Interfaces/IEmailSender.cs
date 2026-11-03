using LmsPlatform.Application.DTOs.Email;

namespace LmsPlatform.Application.Interfaces;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}