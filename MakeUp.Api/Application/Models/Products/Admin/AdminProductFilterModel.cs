namespace Application.Models.Products.Admin;

public class AdminProductFilterModel
{
    /// <summary>Пошук за назвою або slug.</summary>
    public string? Search { get; set; }
    public long? CategoryId { get; set; }
    public long? BrandId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
