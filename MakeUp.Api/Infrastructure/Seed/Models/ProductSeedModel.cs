namespace Infrastructure.Seed.Models;

public class ProductSeedModel
{
    public string Name { get; set; } = string.Empty;
    public string UrlSlug { get; set; } = string.Empty;

    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }

    public string ShortDescription { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DirectionsForUse { get; set; } = string.Empty;

    public long BrandId { get; set; }
    public long CategoryId { get; set; }
}