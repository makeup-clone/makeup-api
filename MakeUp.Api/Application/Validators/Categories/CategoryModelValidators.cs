using Application.Models.Categories;
using FluentValidation;

namespace Application.Validators.Categories;

public abstract class CategoryModelValidatorBase<T> : AbstractValidator<T> where T : CategoryCreateModel
{
    private const long MaxImageBytes = 10 * 1024 * 1024;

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

        RuleFor(x => x.Description)
            .MaximumLength(4000).WithMessage("Опис не повинен перевищувати 4000 символів.");

        RuleFor(x => x.ParentId)
            .GreaterThan(0).When(x => x.ParentId.HasValue).WithMessage("Некоректний Id батьківської категорії.");

        When(x => x.Image is not null, () =>
        {
            RuleFor(x => x.Image!.Length)
                .GreaterThan(0).WithMessage("Файл зображення порожній.")
                .LessThanOrEqualTo(MaxImageBytes).WithMessage("Зображення не повинно перевищувати 10 МБ.");

            RuleFor(x => x.Image!.ContentType)
                .Must(t => t.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                .WithMessage("Файл має бути зображенням.");
        });
    }
}

public class CategoryCreateModelValidator : CategoryModelValidatorBase<CategoryCreateModel>;

public class CategoryUpdateModelValidator : CategoryModelValidatorBase<CategoryUpdateModel>;
