using Application.Models.Products.Admin;
using FluentValidation;

namespace Application.Validators.Products;

public class ProductUpsertModelValidator : AbstractValidator<ProductUpsertModel>
{
    public const int MaxImages = 10;
    public const long MaxImageBytes = 10 * 1024 * 1024;

    public ProductUpsertModelValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Назва є обов'язковою.")
            .MaximumLength(200).WithMessage("Назва не повинна перевищувати 200 символів.");

        RuleFor(x => x.UrlSlug)
            .NotEmpty().WithMessage("Slug є обов'язковим.")
            .MaximumLength(255).WithMessage("Slug не повинен перевищувати 255 символів.")
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage("Slug може містити лише малі латинські літери, цифри та дефіси.");

        RuleFor(x => x.BrandId).GreaterThan(0).WithMessage("Оберіть бренд.");
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Оберіть категорію.");

        RuleFor(x => x.ShortDescription).MaximumLength(500).WithMessage("Короткий опис не повинен перевищувати 500 символів.");
        RuleFor(x => x.Description).MaximumLength(10000).WithMessage("Опис не повинен перевищувати 10000 символів.");
        RuleFor(x => x.DirectionsForUse).MaximumLength(5000).WithMessage("Спосіб застосування не повинен перевищувати 5000 символів.");

        RuleFor(x => x.Variants)
            .NotEmpty().WithMessage("Додайте хоча б один варіант товару.")
            .Must(v => v.Select(x => x.Sku.Trim().ToLowerInvariant()).Distinct().Count() == v.Count)
            .WithMessage("SKU варіантів не повинні повторюватися.");

        RuleForEach(x => x.Variants).ChildRules(v =>
        {
            v.RuleFor(x => x.Sku)
                .NotEmpty().WithMessage("SKU є обов'язковим.")
                .MaximumLength(100).WithMessage("SKU не повинен перевищувати 100 символів.");
            v.RuleFor(x => x.Volume).MaximumLength(100).WithMessage("Об'єм не повинен перевищувати 100 символів.");
            v.RuleFor(x => x.Price).GreaterThan(0).WithMessage("Ціна має бути більшою за 0.");
            v.RuleFor(x => x.OldPrice)
                .Must((variant, oldPrice) => oldPrice is null || oldPrice > variant.Price)
                .WithMessage("Стара ціна має бути більшою за поточну.");
            v.RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0).WithMessage("Кількість не може бути від'ємною.");
        });

        RuleFor(x => x)
            .Must(x => x.ExistingImageIds.Count + x.NewImages.Count <= MaxImages)
            .WithName("NewImages")
            .WithMessage($"Не більше {MaxImages} зображень на товар.");

        RuleFor(x => x.ExistingImageIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Id зображень не повинні повторюватися.");

        RuleForEach(x => x.NewImages)
            .Must(f => f.Length > 0 && f.Length <= MaxImageBytes)
            .WithMessage("Розмір зображення має бути до 10 МБ.")
            .Must(f => f.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Файл має бути зображенням.");
    }
}
