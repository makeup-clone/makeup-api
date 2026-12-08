using Application.Models.Brands;
using Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace Application.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class BrandMapper
{
    public partial BrandModel BrandEntityToBrandModel(BrandEntity entity);

    public partial IQueryable<BrandModel> ProjectToModel(IQueryable<BrandEntity> query);
}
