using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities.Product;

[Table("tblCategoryProductAttributes")]
public class CategoryProductAttributeEntity : BaseEntity<long>
{
    public long CategoryId { get; set; }
    public long ProductAttributeId { get; set; }
    public CategoryEntity Category { get; set; } = null!;
    public ProductAttributeEntity ProductAttribute { get; set; } = null!;
    public int Priority { get; set; }
}