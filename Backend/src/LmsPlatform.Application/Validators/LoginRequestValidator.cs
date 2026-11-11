using FluentValidation;
using LmsPlatform.Application.DTOs.Auth;

namespace LmsPlatform.Application.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().WithMessage("اسم المستخدم أو الإيميل مطلوب")
            .MaximumLength(256).WithMessage("القيمة طويلة جدًا");
        RuleFor(x => x.Password).NotEmpty().WithMessage("كلمة المرور مطلوبة")
            .MaximumLength(128).WithMessage("كلمة المرور طويلة جدًا");
    }
}