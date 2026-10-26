using FluentValidation;
using LmsPlatform.Application.DTOs.Courses;

namespace LmsPlatform.Application.Validators;

public class UpsertSectionRequestValidator : AbstractValidator<UpsertSectionRequest>
{
    public UpsertSectionRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("عنوان القسم مطلوب")
            .MaximumLength(200).WithMessage("العنوان 200 حرف كحد أقصى");
    }
}