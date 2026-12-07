namespace Application.Models.Categories;

public class CategoryCreateModel
{
    /// <example>Догляд за обличчям</example>
    public required string Name { get; set; }

    /// <example>face-care</example>
    public required string UrlSlug { get; set; }

    public int Priority { get; set; }

    /// <summary>
    /// Id батьківської категорії; null — коренева категорія.
    /// </summary>
    /// <example></example>
    public long? ParentId { get; set; }
}
