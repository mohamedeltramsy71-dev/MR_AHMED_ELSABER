using LmsPlatform.Application.DTOs.Email;

namespace LmsPlatform.Application.Interfaces;

public interface IEmailTemplateRenderer
{
    RenderedEmail Render(string? template, EmailModel model);
}