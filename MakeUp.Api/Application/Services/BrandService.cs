using Application.Interfaces;
using Application.Mappers;
using Application.Models.Brands;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class BrandService(IAppDbContext context, BrandMapper brandMapper) : IBrandService
{
    public async Task<List<BrandModel>> GetBrandsAsync(CancellationToken cancellationToken = default)
    {
        return await brandMapper
            .ProjectToModel(context.Brands.AsNoTracking().OrderBy(b => b.Name))
            .ToListAsync(cancellationToken);
    }
}
