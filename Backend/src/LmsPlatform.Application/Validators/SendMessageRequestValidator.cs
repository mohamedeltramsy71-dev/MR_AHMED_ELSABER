using FluentValidation;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Chat;

namespace LmsPlatform.Application.Validators;

public class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.Content).NotEmpty().WithMessage("الرسالة فارغة")
            .MaximumLength(ChatRules.MaxContentLength).WithMessage("الرسالة أطول من المسموح (4000 حرف)");
    }
}