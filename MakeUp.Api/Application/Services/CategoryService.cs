using Application.Interfaces;
using Application.Mappers;
using Application.Models;
using Application.Models.Categories;
using Application.Resources;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Application.Services;

// Прибрано IImageService із конструктора, оскільки категорії більше не працюють із зображеннями
public class CategoryService(IAppDbContext context, 
    CategoryMapper categoryMapper,
    IStringLocalizer<SharedResources> localizer) : ICategoryService
{
    public async Task<List<CategoryModel>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var allCategories = await context.Categories
            .OrderBy(c => c.Priority)
            .ToListAsync(cancellationToken);

        var rootCategories = allCategories
            .Where(c => c.ParentId == null)
            .ToList();

        var models = categoryMapper.MapChildren(rootCategories);
        return models;
    }

    public async Task<CategoryModel?> GetCategoryByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return entity is null ? null : ToModel(entity);
    }

    public async Task<List<CategoryModel>> GetCategoryChildrenByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var children = await context.Categories
            .AsNoTracking()
            .Where(c => c.ParentId == id)
            .ToListAsync(cancellationToken);

        return children.Select(ToModel).ToList();
    }

    public async Task<CategoryModel> CreateCategoryAsync(CategoryCreateModel model, CancellationToken cancellationToken = default)
    {
        await EnsureSlugIsFreeAsync(model.UrlSlug, null, cancellationToken);
        await EnsureParentExistsAsync(model.ParentId, cancellationToken);

        var entity = categoryMapper.CreateModelToEntity(model);
        context.Categories.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return ToModel(entity);
    }

    public async Task<CategoryModel?> UpdateCategoryAsync(long id, CategoryCreateModel model, CancellationToken cancellationToken = default)
    {
        var entity = await context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null)
            return null;

        await EnsureSlugIsFreeAsync(model.UrlSlug, id, cancellationToken);
        await EnsureParentExistsAsync(model.ParentId, cancellationToken);
        await EnsureNoCycleAsync(id, model.ParentId, cancellationToken);

        categoryMapper.UpdateEntity(model, entity);
        await context.SaveChangesAsync(cancellationToken);

        return ToModel(entity);
    }

    public async Task<bool> DeleteCategoryAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null)
            return false;

        if (await context.Categories.AnyAsync(c => c.ParentId == id, cancellationToken))
            throw new InvalidOperationException(localizer["Category_HasSubcategories"].Value);

        if (await context.Products.AnyAsync(p => p.CategoryId == id, cancellationToken))
            throw new InvalidOperationException(localizer["Category_HasProducts"].Value);

        context.Categories.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    private CategoryModel ToModel(CategoryEntity entity)
    {
        var model = categoryMapper.CategoryEntityToCategoryModel(entity);
        model.Children = [];
        return model;
    }

    private async Task EnsureSlugIsFreeAsync(string slug, long? exceptId, CancellationToken cancellationToken)
    {
        var taken = await context.Categories
            .AnyAsync(c => c.UrlSlug == slug && c.Id != exceptId, cancellationToken);

        if (taken)
            throw new InvalidOperationException(localizer["Category_SlugAlreadyExists", slug].Value);
    }

    private async Task EnsureParentExistsAsync(long? parentId, CancellationToken cancellationToken)
    {
        if (parentId is null)
            return;

        if (!await context.Categories.AnyAsync(c => c.Id == parentId, cancellationToken))
            throw new InvalidOperationException(localizer["Category_ParentNotFound"].Value);
    }

    // Нова батьківська категорія не може бути самою категорією або її нащадком
    private async Task EnsureNoCycleAsync(long id, long? newParentId, CancellationToken cancellationToken)
    {
        var currentId = newParentId;
        while (currentId is not null)
        {
            if (currentId == id)
                throw new InvalidOperationException(localizer["Category_SelfOrDescendantCycle"].Value);

            currentId = await context.Categories
                .Where(c => c.Id == currentId)
                .Select(c => c.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}