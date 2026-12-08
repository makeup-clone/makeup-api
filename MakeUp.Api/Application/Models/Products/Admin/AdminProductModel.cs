namespace Application.Models.Products.Admin;

public class AdminProductModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UrlSlug { get; set; } = string.Empty;
    public long BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DirectionsForUse { get; set; } = string.Empty;
    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }
    public DateTime DateCreated { get; set; }
    public List<ProductImageModel> Images { get; set; } = [];
    public List<ProductVariantModel> Variants { get; set; } = [];
}

public class ProductImageModel
{
    public long Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public int Priority { get; set; }
}

public class ProductVariantModel
{
    public long Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Volume { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public int Quantity { get; set; }
    public string? ImageUrl { get; set; }
}
