using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities.Product;

[Table("tblCategoryProductAttributes")]
public class CategoryProductAttributeEntity : BaseEntity<long>
{
    public int CategoryId { get; set; }
    public int ProductAttributeId { get; set; }
    public CategoryEntity Category { get; set; } = null!;
    public ProductAttributeEntity ProductAttribute { get; set; } = null!;
    public int Priority { get; set; };
}