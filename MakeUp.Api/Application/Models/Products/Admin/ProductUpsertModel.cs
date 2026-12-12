using Application.Binders;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Application.Models.Products.Admin;

/// <summary>
/// Модель створення та повного оновлення товару (multipart/form-data).
/// </summary>
public class ProductUpsertModel
{
    /// <example>L'Oreal Paris Telescopic Mascara</example>
    public string Name { get; set; } = string.Empty;

    /// <example>loreal-telescopic-mascara</example>
    public string UrlSlug { get; set; } = string.Empty;

    public long BrandId { get; set; }
    public long CategoryId { get; set; }

    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? DirectionsForUse { get; set; }

    /// <summary>Варіанти: з Id — оновлюються, без Id — створюються, відсутні — видаляються.</summary>
    [FromForm(Name = "Variants")]
    [ModelBinder(BinderType = typeof(ProductVariantsJsonBinder))]
    public List<ProductVariantUpsertModel> Variants { get; set; } = [];

    /// <summary>Лише для оновлення: Id наявних зображень, які лишаються, у потрібному порядку.</summary>
    public List<long> ExistingImageIds { get; set; } = [];

    /// <summary>Нові зображення; додаються після наявних.</summary>
    public List<IFormFile> NewImages { get; set; } = [];
}

public class ProductVariantUpsertModel
{
    public long? Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? Volume { get; set; }
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public int Quantity { get; set; }
}
