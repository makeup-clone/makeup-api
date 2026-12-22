using Application.Models.Products;
using Application.Models;

namespace Application.Interfaces;
public interface IProductService
{
    Task<PagedResult<ProductItemDto>> GetProductsAsync(ProductFilterModel filter);
}