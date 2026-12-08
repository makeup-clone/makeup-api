namespace Application.Models.Products.Admin;

public class AdminProductListItemModel
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UrlSlug { get; set; } = string.Empty;
    public long BrandId { get; set; }
    public string BrandName { get; set; } = string.Empty;
    public long CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? MainImageUrl { get; set; }
    public decimal? MinPrice { get; set; }
    public int VariantsCount { get; set; }
    public int TotalQuantity { get; set; }
    public DateTime DateCreated { get; set; }
}
