using Application.Models.Products;
using Domain.Entities;
using Domain.Entities.Product;
using Riok.Mapperly.Abstractions;

namespace Application.Mappers;

[Mapper]
public partial class ProductMapper
{
    //Допоміжний явний метод для мапінгу ProductEntity в ProductItemDto
    [MapperIgnoreTarget(nameof(ProductItemDto.MainImageUrl))]
    [MapperIgnoreTarget(nameof(ProductItemDto.Volume))]
    [MapperIgnoreTarget(nameof(ProductItemDto.Price))]
    [MapperIgnoreTarget(nameof(ProductItemDto.OldPrice))]
    private partial ProductItemDto MapEntity(ProductEntity entity);
    public ProductItemDto ProductEntityToProductModel(ProductEntity entity)
    {
        var dto = MapEntity(entity);

        var mainImage = entity.ProductImages?
            .OrderBy(img => img.Priority)
            .FirstOrDefault();

        if (mainImage != null)
            dto.MainImageUrl = mainImage.ImageUrl;

        var variant = entity.Variants?.MinBy(v => v.Price);
        if (variant != null)
        {
            dto.Volume = variant.Volume;
            dto.Price = variant.Price;
            dto.OldPrice = variant.OldPrice;
        }

        return dto;
    }

    public List<ProductItemDto> MapProducts(ICollection<ProductEntity>? entities)
    {
        return entities?.Select(ProductEntityToProductModel).ToList() ?? [];
    }
}