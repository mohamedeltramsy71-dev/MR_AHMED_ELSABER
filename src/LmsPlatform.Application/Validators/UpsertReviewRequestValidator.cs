using FluentValidation;
using LmsPlatform.Application.DTOs.Reviews;

namespace LmsPlatform.Application.Validators;

public class UpsertReviewRequestValidator : AbstractValidator<UpsertReviewRequest>
{
    public UpsertReviewRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage("التقييم من 1 إلى 5");

        RuleFor(x => x.ContentRating).InclusiveBetween(1, 5).WithMessage("تقييم المحتوى من 1 إلى 5")
            .When(x => x.ContentRating.HasValue);

        RuleFor(x => x.ExplanationRating).InclusiveBetween(1, 5).WithMessage("تقييم الشرح من 1 إلى 5")
            .When(x => x.ExplanationRating.HasValue);

        RuleFor(x => x.LikedText).MaximumLength(2000).WithMessage("2000 حرف كحد أقصى");
        RuleFor(x => x.ImproveText).MaximumLength(2000).WithMessage("2000 حرف كحد أقصى");
    }
}