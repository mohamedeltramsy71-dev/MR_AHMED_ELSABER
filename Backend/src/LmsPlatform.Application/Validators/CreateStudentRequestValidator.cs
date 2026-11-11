using FluentValidation;
using LmsPlatform.Application.Common;
using LmsPlatform.Application.DTOs.Students;

namespace LmsPlatform.Application.Validators;

public class CreateStudentRequestValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("الاسم الكامل مطلوب")
            .Length(2, 150).WithMessage("الاسم من 2 إلى 150 حرفًا");

        RuleFor(x => x.UserName).NotEmpty().WithMessage("اسم المستخدم مطلوب")
            .Length(3, 50).WithMessage("اسم المستخدم من 3 إلى 50 حرفًا")
            .Matches("^[A-Za-z0-9._-]+$").WithMessage("حروف إنجليزية وأرقام و . _ - فقط");

        RuleFor(x => x.Email).NotEmpty().WithMessage("الإيميل مطلوب")
            .EmailAddress().WithMessage("صيغة الإيميل غير صحيحة")
            .MaximumLength(256).WithMessage("الإيميل طويل جدًا");

        RuleFor(x => x.Email).Custom((email, ctx) =>
        {
            var fix = EmailTypos.Suggest(email);
            if (fix is not null)
                ctx.AddFailure($"الإيميل يبدو فيه خطأ إملائي، هل تقصد {fix}؟");
        });

        RuleFor(x => x.Phone)
            .Matches(@"^\+?[0-9]+$").WithMessage("أرقام و + فقط")
            .Length(7, 20).WithMessage("الهاتف من 7 إلى 20 رقمًا")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.Password).NotEmpty().WithMessage("كلمة المرور مطلوبة")
            .MinimumLength(8).WithMessage("كلمة المرور 8 أحرف على الأقل")
            .MaximumLength(64).WithMessage("كلمة المرور 64 حرفًا كحد أقصى")
            .Matches("[A-Za-z]").WithMessage("يجب أن تحتوي على حرف")
            .Matches("[0-9]").WithMessage("يجب أن تحتوي على رقم");

        RuleFor(x => x.LevelId).GreaterThan(0).WithMessage("المستوى مطلوب");
    }
}