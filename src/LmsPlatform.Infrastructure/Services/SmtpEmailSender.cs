using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Email;
using LmsPlatform.Application.Interfaces;
using LmsPlatform.Application.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LmsPlatform.Infrastructure.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _opt;

    public SmtpEmailSender(IOptions<EmailOptions> opt) => _opt = opt.Value;

    public async Task SendAsync(EmailMessage m, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_opt.Host)
            || string.IsNullOrWhiteSpace(_opt.UserName)
            || string.IsNullOrWhiteSpace(_opt.Password))
            throw new EmailNotConfiguredException();

        var fromAddress = string.IsNullOrWhiteSpace(_opt.FromAddress) ? _opt.UserName : _opt.FromAddress;

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_opt.FromName, fromAddress));
        message.To.Add(MailboxAddress.Parse(m.To));
        message.Subject = m.Subject;

        var body = new BodyBuilder
        {
            HtmlBody = m.HtmlBody,
            TextBody = m.TextBody ?? HtmlText.ToPlainText(m.HtmlBody)
        };
        foreach (var a in m.Attachments)
            body.Attachments.Add(a.FileName, a.Content);

        message.Body = body.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_opt.Host, _opt.Port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(_opt.UserName, _opt.Password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}