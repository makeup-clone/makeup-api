using Application.Interfaces;
using Application.Mappers;
using Application.Models;
using Application.Models.Products;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;


namespace Application.Services;

public class ProductService(IAppDbContext context, ProductMapper mapper, ICategoryService categoryService) : IProductService
{
    public async Task<PagedResult<ProductItemDto>> GetProductsAsync(ProductFilterModel filter)
    {
        var query = context.Products.AsNoTracking();

        if (filter.CategoryId is not null)
        {
            var rootCategoryId = filter.CategoryId.Value;
            var children = await categoryService.GetCategoryChildrenByIdAsync(rootCategoryId);

            var categoryIds = children
                .Select(c => c.Id)
                .Append(rootCategoryId)
                .ToHashSet();

            query = query.Where(p => categoryIds.Contains(p.CategoryId));
        }

        var totalCount = await query.CountAsync();
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var allProducts = await query
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Brand)
            .Include(p => p.Category)
            .Include(p => p.ProductImages)
            .Include(p => p.Variants)
            .AsSplitQuery()
            .ToListAsync();

        return new PagedResult<ProductItemDto> {
            Items = mapper.MapProducts(allProducts),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
