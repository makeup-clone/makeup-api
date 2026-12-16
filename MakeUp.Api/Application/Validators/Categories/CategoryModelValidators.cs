using Application.Models.Categories;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Categories;

public abstract class CategoryModelValidatorBase<T> : AbstractValidator<T> where T : CategoryCreateModel
{

    protected CategoryModelValidatorBase(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(localizer["AdminCategory_NameRequired"])
            .MaximumLength(200).WithMessage(localizer["AdminCategory_NameMaxLength", 200]);

        RuleFor(x => x.UrlSlug)
            .NotEmpty().WithMessage(localizer["AdminCategory_SlugRequired"])
            .MaximumLength(255).WithMessage(localizer["AdminCategory_SlugMaxLength", 255])
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage(localizer["AdminCategory_SlugInvalidFormat"]);


        RuleFor(x => x.Priority)
            .GreaterThanOrEqualTo(0).WithMessage(localizer["AdminCategory_PriorityMinValue", 0]);

        RuleFor(x => x.ParentId)
            .GreaterThan(0).When(x => x.ParentId.HasValue).WithMessage(localizer["AdminCategory_ParentIdMinValue", 0]);
    }
}

public class CategoryCreateModelValidator(IStringLocalizer<SharedResources> localizer) : CategoryModelValidatorBase<CategoryCreateModel>(localizer);
