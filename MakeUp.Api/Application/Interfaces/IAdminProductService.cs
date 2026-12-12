using Application.Models;
using Application.Models.Products.Admin;

namespace Application.Interfaces;

public interface IAdminProductService
{
    Task<PagedResult<AdminProductListItemModel>> GetProductsAsync(AdminProductFilterModel filter, CancellationToken cancellationToken = default);

    /// <returns>Товар або null, якщо не знайдено.</returns>
    Task<AdminProductModel?> GetProductByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <exception cref="InvalidOperationException">Slug зайнятий, бренду або категорії не існує.</exception>
    Task<AdminProductModel> CreateProductAsync(ProductUpsertModel model, CancellationToken cancellationToken = default);

    /// <returns>Оновлений товар або null, якщо не знайдено.</returns>
    /// <exception cref="InvalidOperationException">Slug зайнятий, бренду/категорії не існує, чужий Id варіанта чи зображення.</exception>
    Task<AdminProductModel?> UpdateProductAsync(long id, ProductUpsertModel model, CancellationToken cancellationToken = default);

    /// <returns>false, якщо товар не знайдено.</returns>
    Task<bool> DeleteProductAsync(long id, CancellationToken cancellationToken = default);
}
