using Application.Models.Products;

namespace Application.Interfaces;
public interface IProductService
{
    Task<List<ProductItemDto>> GetProductsAsync();

    Task<List<ProductItemDto>> GetProductsByCategoryAsync(int categoryId);
}