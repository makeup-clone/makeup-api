using Application.Models.Products.Admin;
using Domain.Entities.Product;
using Riok.Mapperly.Abstractions;

namespace Application.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class AdminProductMapper
{
    // BrandName / CategoryName Mapperly бере з Brand.Name / Category.Name (flattening)
    [MapProperty(nameof(ProductEntity.ProductImages), nameof(AdminProductModel.Images))]
    private partial AdminProductModel MapDetails(ProductEntity entity);

    private partial ProductImageModel MapImage(ProductImageEntity entity);

    private partial ProductVariantModel MapVariant(ProductVariantEntity entity);

    [MapperIgnoreTarget(nameof(AdminProductListItemModel.MainImageUrl))]
    [MapperIgnoreTarget(nameof(AdminProductListItemModel.MinPrice))]
    [MapperIgnoreTarget(nameof(AdminProductListItemModel.VariantsCount))]
    [MapperIgnoreTarget(nameof(AdminProductListItemModel.TotalQuantity))]
    private partial AdminProductListItemModel MapListItem(ProductEntity entity);

    public AdminProductModel ToModel(ProductEntity entity)
    {
        var model = MapDetails(entity);
        model.Images = model.Images.OrderBy(i => i.Priority).ThenBy(i => i.Id).ToList();
        model.Variants = model.Variants.OrderBy(v => v.Id).ToList();
        return model;
    }

    public AdminProductListItemModel ToListItem(ProductEntity entity)
    {
        var model = MapListItem(entity);
        model.MainImageUrl = entity.ProductImages.OrderBy(i => i.Priority).FirstOrDefault()?.ImageUrl
                             ?? entity.Variants.FirstOrDefault(v => v.ImageUrl != null)?.ImageUrl;
        model.MinPrice = entity.Variants.Count > 0 ? entity.Variants.Min(v => v.Price) : null;
        model.VariantsCount = entity.Variants.Count;
        model.TotalQuantity = entity.Variants.Sum(v => v.Quantity);
        return model;
    }
}
