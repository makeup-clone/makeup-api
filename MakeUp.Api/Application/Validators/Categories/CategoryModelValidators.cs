using Application.Models.Categories;
using FluentValidation;

namespace Application.Validators.Categories;

public abstract class CategoryModelValidatorBase<T> : AbstractValidator<T> where T : CategoryCreateModel
{

    protected CategoryModelValidatorBase()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Назва є обов'язковою.")
            .MaximumLength(200).WithMessage("Назва не повинна перевищувати 200 символів.");

        RuleFor(x => x.UrlSlug)
            .NotEmpty().WithMessage("Slug є обов'язковим.")
            .MaximumLength(255).WithMessage("Slug не повинен перевищувати 255 символів.")
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage("Slug може містити лише малі латинські літери, цифри та дефіси.");

        RuleFor(x => x.Priority)
            .GreaterThanOrEqualTo(0).WithMessage("Пріоритет не може бути від'ємним.");

        RuleFor(x => x.ParentId)
            .GreaterThan(0).When(x => x.ParentId.HasValue).WithMessage("Некоректний Id батьківської категорії.");
    }
}

public class CategoryCreateModelValidator : CategoryModelValidatorBase<CategoryCreateModel>;
