using Microsoft.AspNetCore.Http;

namespace Application.Models.Categories;

public class CategoryCreateModel
{
    /// <example>Догляд за обличчям</example>
    public string Name { get; set; } = string.Empty;

    /// <example>face-care</example>
    public string UrlSlug { get; set; } = string.Empty;

    public int Priority { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// Id батьківської категорії; null — коренева категорія.
    /// </summary>
    public long? ParentId { get; set; }

    public IFormFile? Image { get; set; }
}
