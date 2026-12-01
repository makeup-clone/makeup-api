using Application.Interfaces;
using Application.Mappers;
using Application.Models;
using Application.Models.Categories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class CategoryService(IAppDbContext context, CategoryMapper categoryMapper, IImageService imageService) : ICategoryService
{
    private const int ImageMaxSize = 800;

    public async Task<List<CategoryModel>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var allCategories = await context.Categories
            .OrderBy(c => c.Priority)
            .ToListAsync(cancellationToken);

        var rootCategories = allCategories
            .Where(c => c.ParentId == null)
            .ToList();

        var models = categoryMapper.MapChildren(rootCategories);
        ApplyImageUrls(models);
        return models;
    }

    public async Task<CategoryModel?> GetCategoryByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return entity is null ? null : ToModel(entity);
    }

    public async Task<CategoryModel> CreateCategoryAsync(CategoryCreateModel model, CancellationToken cancellationToken = default)
    {
        await EnsureSlugIsFreeAsync(model.UrlSlug, null, cancellationToken);
        await EnsureParentExistsAsync(model.ParentId, cancellationToken);

        var entity = categoryMapper.CreateModelToEntity(model);

        if (model.Image is not null)
            entity.Image = await imageService.UploadImageAsync(model.Image, ImageMaxSize, ImageMaxSize, cancellationToken);

        try
        {
            context.Categories.Add(entity);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (entity.Image is not null)
                imageService.DeleteImage(entity.Image);
            throw;
        }

        return ToModel(entity);
    }

    public async Task<CategoryModel?> UpdateCategoryAsync(long id, CategoryUpdateModel model, CancellationToken cancellationToken = default)
    {
        var entity = await context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null)
            return null;

        await EnsureSlugIsFreeAsync(model.UrlSlug, id, cancellationToken);
        await EnsureParentExistsAsync(model.ParentId, cancellationToken);
        await EnsureNoCycleAsync(id, model.ParentId, cancellationToken);

        var oldImage = entity.Image;
        string? newImage = null;

        categoryMapper.UpdateEntity(model, entity);

        if (model.Image is not null)
        {
            newImage = await imageService.UploadImageAsync(model.Image, ImageMaxSize, ImageMaxSize, cancellationToken);
            entity.Image = newImage;
        }
        else if (model.RemoveImage)
        {
            entity.Image = null;
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (newImage is not null)
                imageService.DeleteImage(newImage);
            throw;
        }

        // Старий файл видаляємо лише після успішного збереження
        if (oldImage is not null && oldImage != entity.Image)
            imageService.DeleteImage(oldImage);

        return ToModel(entity);
    }

    public async Task<bool> DeleteCategoryAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null)
            return false;

        if (await context.Categories.AnyAsync(c => c.ParentId == id, cancellationToken))
            throw new InvalidOperationException("Неможливо видалити категорію, яка містить підкатегорії.");

        if (await context.Products.AnyAsync(p => p.CategoryId == id, cancellationToken))
            throw new InvalidOperationException("Неможливо видалити категорію, яка містить товари.");

        context.Categories.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);

        if (entity.Image is not null)
            imageService.DeleteImage(entity.Image);

        return true;
    }

    private CategoryModel ToModel(CategoryEntity entity)
    {
        var model = categoryMapper.CategoryEntityToCategoryModel(entity);
        model.Children = [];
        ApplyImageUrls([model]);
        return model;
    }

    // У БД зберігається лише ім'я файлу; клієнту віддаємо повний URL
    private void ApplyImageUrls(IEnumerable<CategoryModel> models)
    {
        foreach (var model in models)
        {
            if (!string.IsNullOrWhiteSpace(model.Image) && !model.Image.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                model.Image = imageService.BuildImageUrl(model.Image);

            ApplyImageUrls(model.Children);
        }
    }

    private async Task EnsureSlugIsFreeAsync(string slug, long? exceptId, CancellationToken cancellationToken)
    {
        var taken = await context.Categories
            .AnyAsync(c => c.UrlSlug == slug && c.Id != exceptId, cancellationToken);

        if (taken)
            throw new InvalidOperationException($"Категорія зі slug '{slug}' вже існує.");
    }

    private async Task EnsureParentExistsAsync(long? parentId, CancellationToken cancellationToken)
    {
        if (parentId is null)
            return;

        if (!await context.Categories.AnyAsync(c => c.Id == parentId, cancellationToken))
            throw new InvalidOperationException("Батьківську категорію не знайдено.");
    }

    // Нова батьківська категорія не може бути самою категорією або її нащадком
    private async Task EnsureNoCycleAsync(long id, long? newParentId, CancellationToken cancellationToken)
    {
        var currentId = newParentId;
        while (currentId is not null)
        {
            if (currentId == id)
                throw new InvalidOperationException("Категорія не може бути вкладена сама в себе або у свою підкатегорію.");

            currentId = await context.Categories
                .Where(c => c.Id == currentId)
                .Select(c => c.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
