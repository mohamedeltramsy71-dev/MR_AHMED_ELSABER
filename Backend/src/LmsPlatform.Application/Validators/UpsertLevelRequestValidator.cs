using FluentValidation;
using LmsPlatform.Application.DTOs.Levels;

namespace LmsPlatform.Application.Validators;

public class UpsertLevelRequestValidator : AbstractValidator<UpsertLevelRequest>
{
    public UpsertLevelRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("اسم المستوى مطلوب")
            .MaximumLength(100).WithMessage("اسم المستوى 100 حرف كحد أقصى");
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0).WithMessage("الترتيب لا يقل عن صفر");
    }
}