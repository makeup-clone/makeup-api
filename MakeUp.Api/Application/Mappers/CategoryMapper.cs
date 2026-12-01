using Application.Models;
using Application.Models.Categories;
using Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace Application.Mappers;

[Mapper]
public partial class CategoryMapper
{
    [MapProperty(nameof(CategoryEntity.Children), nameof(CategoryModel.Children))]
    public partial CategoryModel CategoryEntityToCategoryModel(CategoryEntity entity);

    // Допоміжний явний метод для колекції Children
    public partial List<CategoryModel> MapChildren(ICollection<CategoryEntity>? children);


    [MapperIgnoreTarget(nameof(CategoryEntity.Children))]
    public partial CategoryEntity CategoryModelToCategoryEntity(CategoryModel model);

    // Зображення обробляється окремо в CategoryService
    [MapperIgnoreSource(nameof(CategoryCreateModel.Image))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Image))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Id))]
    [MapperIgnoreTarget(nameof(CategoryEntity.IsDeleted))]
    [MapperIgnoreTarget(nameof(CategoryEntity.DateCreated))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Parent))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Children))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Products))]
    public partial CategoryEntity CreateModelToEntity(CategoryCreateModel model);

    [MapperIgnoreSource(nameof(CategoryUpdateModel.Image))]
    [MapperIgnoreSource(nameof(CategoryUpdateModel.RemoveImage))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Image))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Id))]
    [MapperIgnoreTarget(nameof(CategoryEntity.IsDeleted))]
    [MapperIgnoreTarget(nameof(CategoryEntity.DateCreated))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Parent))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Children))]
    [MapperIgnoreTarget(nameof(CategoryEntity.Products))]
    public partial void UpdateEntity(CategoryUpdateModel model, [MappingTarget] CategoryEntity entity);
}
