using Application.Models;
using Application.Models.Categories;

namespace Application.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryModel>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    /// <returns>Категорія без дочірніх або null, якщо не знайдено.</returns>
    Task<CategoryModel?> GetCategoryByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<List<CategoryModel>> GetCategoryChildrenByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <exception cref="InvalidOperationException">Slug зайнятий або батьківської категорії не існує.</exception>
    Task<CategoryModel> CreateCategoryAsync(CategoryCreateModel model, CancellationToken cancellationToken = default);

    /// <returns>Оновлена категорія або null, якщо не знайдено.</returns>
    /// <exception cref="InvalidOperationException">Slug зайнятий, батька не існує або утворюється цикл.</exception>
    Task<CategoryModel?> UpdateCategoryAsync(long id, CategoryCreateModel model, CancellationToken cancellationToken = default);

    /// <returns>false, якщо категорію не знайдено.</returns>
    /// <exception cref="InvalidOperationException">Категорія має підкатегорії або товари.</exception>
    Task<bool> DeleteCategoryAsync(long id, CancellationToken cancellationToken = default);
}
