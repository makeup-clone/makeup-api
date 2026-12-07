namespace Infrastructure.Seed.Models;
public class CategorySeedModel
{
    public string Name { get; set; } = string.Empty;
    public string UrlSlug { get; set; } = string.Empty;
    public int Priority { get; set; }

    public ICollection<CategorySeedModel> Children { get; set; } = [];
}
