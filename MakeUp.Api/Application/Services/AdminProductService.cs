using Application.Interfaces;
using Application.Mappers;
using Application.Models;
using Application.Models.Products.Admin;
using Application.Resources;
using Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Application.Services;

public class AdminProductService(
    IAppDbContext context,
    IImageService imageService,
    AdminProductMapper mapper, 
    IStringLocalizer<SharedResources> localizer) : IAdminProductService
{
    private const int ImageMaxSize = 1200;
    private const int ImageQuality = 85;
    private const int MaxPageSize = 100;

    public async Task<PagedResult<AdminProductListItemModel>> GetProductsAsync(AdminProductFilterModel filter, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);

        var query = context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.UrlSlug.Contains(term));
        }

        if (filter.CategoryId is not null)
        {
            var allCategories = await context.Categories
                .AsNoTracking()
                .Select(c => new { c.Id, c.ParentId })
                .ToListAsync(cancellationToken);

            var categoryPairs = allCategories.Select(c => (c.Id, c.ParentId));
            var targetIds = CollectDescendantIds(categoryPairs, filter.CategoryId.Value);
            query = query.Where(p => targetIds.Contains(p.CategoryId));
        }


        if (filter.BrandId is not null)
            query = query.Where(p => p.BrandId == filter.BrandId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .OrderByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.ProductImages)
            .Include(p => p.Variants)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminProductListItemModel>
        {
            Items = entities.Select(mapper.ToListItem).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<AdminProductModel?> GetProductByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await LoadProductAsync(id, tracking: false, cancellationToken);
        return entity is null ? null : mapper.ToModel(entity);
    }

    public async Task<AdminProductModel> CreateProductAsync(ProductUpsertModel model, CancellationToken cancellationToken = default)
    {
        await EnsureReferencesAsync(model, null, cancellationToken);

        var entity = new ProductEntity();
        ApplyFields(model, entity);

        foreach (var variant in model.Variants)
            entity.Variants.Add(ApplyVariant(variant, new ProductVariantEntity()));

        var uploaded = await UploadImagesAsync(model, entity, startPriority: 0, cancellationToken);

        try
        {
            context.Products.Add(entity);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DeleteFiles(uploaded);
            throw;
        }

        return (await GetProductByIdAsync(entity.Id, cancellationToken))!;
    }

    public async Task<AdminProductModel?> UpdateProductAsync(long id, ProductUpsertModel model, CancellationToken cancellationToken = default)
    {
        var entity = await LoadProductAsync(id, tracking: true, cancellationToken);
        if (entity is null)
            return null;

        await EnsureReferencesAsync(model, id, cancellationToken);
        ApplyFields(model, entity);

        // Варіанти: оновити наявні, створити нові, відсутні — soft delete
        var existingVariants = entity.Variants.ToDictionary(v => v.Id);
        if (model.Variants.Any(v => v.Id is not null && !existingVariants.ContainsKey(v.Id.Value)))
            throw new InvalidOperationException(localizer["AdminProduct_VariantNotBelongsToProduct"].Value);

        var keptVariantIds = model.Variants.Where(v => v.Id is not null).Select(v => v.Id!.Value).ToHashSet();
        foreach (var removed in entity.Variants.Where(v => !keptVariantIds.Contains(v.Id)).ToList())
            context.ProductVariants.Remove(removed);

        foreach (var variant in model.Variants)
        {
            if (variant.Id is { } variantId)
                ApplyVariant(variant, existingVariants[variantId]);
            else
                entity.Variants.Add(ApplyVariant(variant, new ProductVariantEntity()));
        }

        // Зображення: лишаються ExistingImageIds у заданому порядку, нові додаються в кінець
        var existingImages = entity.ProductImages.ToDictionary(i => i.Id);
        if (model.ExistingImageIds.Any(imageId => !existingImages.ContainsKey(imageId)))
            throw new InvalidOperationException(localizer["AdminProduct_ImageNotBelongsToProduct"].Value);

        // Прибрані зображення позначаються IsDeleted, файли лишаються на диску
        var removedImages = entity.ProductImages.Where(i => !model.ExistingImageIds.Contains(i.Id)).ToList();
        foreach (var removed in removedImages)
            context.ProductImages.Remove(removed);

        for (var i = 0; i < model.ExistingImageIds.Count; i++)
            existingImages[model.ExistingImageIds[i]].Priority = i;

        var uploaded = await UploadImagesAsync(model, entity, model.ExistingImageIds.Count, cancellationToken);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DeleteFiles(uploaded);
            throw;
        }

        return await GetProductByIdAsync(id, cancellationToken);
    }

    // Soft delete: товар і пов'язані записи позначаються IsDeleted, файли зображень лишаються на диску
    public async Task<bool> DeleteProductAsync(long id, CancellationToken cancellationToken = default)
    {
        var entity = await context.Products
            .Include(p => p.ProductImages)
            .Include(p => p.Variants)
            .Include(p => p.Reviews)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (entity is null)
            return false;

        // Зображення, варіанти й відгуки позначаються видаленими каскадно (вони завантажені).
        // Зв'язки з атрибутами не змінюються — їх приховує фільтр за видаленим товаром.
        context.Carts.RemoveRange(await context.Carts.Where(c => c.ProductId == id).ToListAsync(cancellationToken));
        context.Favorites.RemoveRange(await context.Favorites.Where(f => f.ProductId == id).ToListAsync(cancellationToken));
        context.Products.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);

        return true;
    }

    private Task<ProductEntity?> LoadProductAsync(long id, bool tracking, CancellationToken cancellationToken)
    {
        var query = context.Products
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.ProductImages)
            .Include(p => p.Variants)
            .AsSplitQuery();

        if (!tracking)
            query = query.AsNoTracking();

        return query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    private async Task EnsureReferencesAsync(ProductUpsertModel model, long? exceptId, CancellationToken cancellationToken)
    {
        if (await context.Products.AnyAsync(p => p.UrlSlug == model.UrlSlug && p.Id != exceptId, cancellationToken))
            throw new InvalidOperationException(localizer["AdminProduct_SlugAlreadyExists", model.UrlSlug].Value);

        if (!await context.Brands.AnyAsync(b => b.Id == model.BrandId, cancellationToken))
            throw new InvalidOperationException(localizer["AdminProduct_BrandNotFound"].Value);

        if (!await context.Categories.AnyAsync(c => c.Id == model.CategoryId, cancellationToken))
            throw new InvalidOperationException(localizer["AdminProduct_CategoryNotFound"].Value);
    }

    private static void ApplyFields(ProductUpsertModel model, ProductEntity entity)
    {
        entity.Name = model.Name.Trim();
        entity.UrlSlug = model.UrlSlug.Trim();
        entity.BrandId = model.BrandId;
        entity.CategoryId = model.CategoryId;
        entity.ShortDescription = model.ShortDescription?.Trim() ?? string.Empty;
        entity.Description = model.Description?.Trim() ?? string.Empty;
        entity.DirectionsForUse = model.DirectionsForUse?.Trim() ?? string.Empty;
    }

    private static ProductVariantEntity ApplyVariant(ProductVariantUpsertModel model, ProductVariantEntity entity)
    {
        entity.Sku = model.Sku.Trim();
        entity.Volume = model.Volume?.Trim() ?? string.Empty;
        entity.Price = model.Price;
        entity.OldPrice = model.OldPrice;
        entity.Quantity = model.Quantity;
        return entity;
    }

    private async Task<List<string>> UploadImagesAsync(ProductUpsertModel model, ProductEntity entity, int startPriority, CancellationToken cancellationToken)
    {
        var uploaded = new List<string>();
        try
        {
            foreach (var file in model.NewImages)
            {
                var fileName = await imageService.UploadImageAsync(file, ImageMaxSize, ImageMaxSize, cancellationToken, ImageQuality);
                var url = imageService.BuildImageUrl(fileName);
                uploaded.Add(url);
                entity.ProductImages.Add(new ProductImageEntity { ImageUrl = url, Priority = startPriority++ });
            }
        }
        catch
        {
            DeleteFiles(uploaded);
            throw;
        }

        return uploaded;
    }

    // Прибирає лише щойно завантажені файли при помилці збереження; зовнішні URL (seed) не чіпаємо
    private void DeleteFiles(IEnumerable<string> urls)
    {
        var localPrefix = imageService.BuildImageUrl(string.Empty);
        foreach (var url in urls.Where(u => u.StartsWith(localPrefix, StringComparison.OrdinalIgnoreCase)))
            imageService.DeleteImage(url);
    }

    private static HashSet<long> CollectDescendantIds(
    IEnumerable<(long Id, long? ParentId)> categories,
    long rootId)
    {
        var childrenByParent = categories
            .Where(c => c.ParentId.HasValue)
            .GroupBy(c => c.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(c => c.Id).ToList());

        var result = new HashSet<long> { rootId };
        var queue = new Queue<long>();
        queue.Enqueue(rootId);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            if (!childrenByParent.TryGetValue(currentId, out var children))
                continue;

            foreach (var childId in children)
            {
                if (result.Add(childId))
                    queue.Enqueue(childId);
            }
        }

        return result;
    }
}
