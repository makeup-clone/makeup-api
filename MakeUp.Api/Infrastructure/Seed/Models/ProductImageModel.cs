namespace Infrastructure.Seed.Models;

public class ProductImageModel
{
    public string ImageUrl { get; set; } = string.Empty;
    public int Priority { get; set; }
    public int ProductId { get; set; }
}