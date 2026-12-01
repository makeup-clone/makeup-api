using Application.Interfaces;
using Application.Mappers;
using Application.Models.Products;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class ProductService(IAppDbContext context, ProductMapper productMapper) : IProductService
{
    public async Task<List<ProductItemDto>> GetProductsAsync()
    {
        var allProducts = await context.Products
            .Include(p => p.ProductImages)
            .Include(v => v.Variants)
            .ToListAsync();

        return productMapper.MapProducts(allProducts);
    }

    public async Task<List<ProductItemDto>> GetProductsByCategoryAsync(int categoryId)
    {
        var allProducts = await context.Products
            .Include(p => p.ProductImages)
            .Include(v => v.Variants)
            .Where(p => p.CategoryId == categoryId)
            .ToListAsync();

        return productMapper.MapProducts(allProducts);
    }
}
