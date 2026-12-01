using System.ComponentModel.DataAnnotations.Schema;

namespace Application.Models.Products;

public class ProductItemDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UrlSlug { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;

    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }

    public string? MainImageUrl { get; set; }

    public string Volume { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
}
