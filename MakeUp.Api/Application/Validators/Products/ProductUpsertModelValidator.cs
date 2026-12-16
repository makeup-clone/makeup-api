using Application.Models.Products.Admin;
using Application.Resources;
using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Application.Validators.Products;

public class ProductUpsertModelValidator : AbstractValidator<ProductUpsertModel>
{
    public const int MaxImages = 10;
    public const long MaxImageBytes = 10 * 1024 * 1024;

    public ProductUpsertModelValidator(IStringLocalizer<SharedResources> localizer)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(localizer["AdminProduct_NameRequired"])
            .MaximumLength(200).WithMessage(localizer["AdminProduct_NameMaxLength", 200]);

        RuleFor(x => x.UrlSlug)
            .NotEmpty().WithMessage(localizer["AdminProduct_SlugRequired"])
            .MaximumLength(255).WithMessage(localizer["AdminProduct_SlugMaxLength", 255])
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage(localizer["AdminProduct_SlugInvalidFormat"]);

        RuleFor(x => x.BrandId).GreaterThan(0).WithMessage(localizer["AdminProduct_BrandRequired"]);
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage(localizer["AdminProduct_CategoryRequired"]);

        RuleFor(x => x.ShortDescription).MaximumLength(500).WithMessage(localizer["AdminProduct_ShortDescriptionMaxLength", 500]);
        RuleFor(x => x.Description).MaximumLength(10000).WithMessage(localizer["AdminProduct_DescriptionMaxLength", 10000]);
        RuleFor(x => x.DirectionsForUse).MaximumLength(5000).WithMessage(localizer["AdminProduct_DirectionsForUseMaxLength", 5000]);

        RuleFor(x => x.Variants)
            .NotEmpty().WithMessage(localizer["AdminProduct_VariantsRequired"])
            .Must(v => v.Select(x => x.Sku.Trim().ToLowerInvariant()).Distinct().Count() == v.Count)
            .WithMessage(localizer["AdminProduct_DuplicateVariantSku"]);

        RuleForEach(x => x.Variants).ChildRules(v =>
        {
            v.RuleFor(x => x.Sku)
                .NotEmpty().WithMessage(localizer["AdminProduct_VariantSkuRequired"])
                .MaximumLength(100).WithMessage(localizer["AdminProduct_VariantSkuMaxLength", 100]);
            v.RuleFor(x => x.Volume).MaximumLength(100).WithMessage(localizer["AdminProduct_VariantVolumeMaxLength", 100]);
            v.RuleFor(x => x.Price).GreaterThan(0).WithMessage(localizer["AdminProduct_VariantPriceMinValue", 0]);
            v.RuleFor(x => x.OldPrice)
                .Must((variant, oldPrice) => oldPrice is null || oldPrice > variant.Price)
                .WithMessage(localizer["AdminProduct_VariantOldPriceMustBeGreater"]);
            v.RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0).WithMessage(localizer["AdminProduct_VariantQuantityMinValue", 0]);
        });

        RuleFor(x => x)
            .Must(x => x.ExistingImageIds.Count + x.NewImages.Count <= MaxImages)
            .WithName("NewImages")
            .WithMessage(localizer["AdminProduct_MaxImagesExceeded", MaxImages]);

        RuleFor(x => x.ExistingImageIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage(localizer["AdminProduct_DuplicateImageIds"]);

        RuleForEach(x => x.NewImages)
            .Must(f => f.Length > 0 && f.Length <= MaxImageBytes)
            .WithMessage(localizer["AdminProduct_ImageMaxSizeMb", 10])
            .Must(f => f.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            .WithMessage(localizer["AdminProduct_InvalidImageType"]);
    }
}
