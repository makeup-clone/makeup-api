using Application.Models.Brands;

namespace Application.Interfaces;

public interface IBrandService
{
    Task<List<BrandModel>> GetBrandsAsync(CancellationToken cancellationToken = default);
}
