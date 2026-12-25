using Domain.Entities;
using Domain.Entities.Identity;
using Domain.Entities.Product;
using Microsoft.EntityFrameworkCore;

namespace Application.Interfaces;

public interface IAppDbContext
{
    DbSet<UserEntity> Users { get; }
    DbSet<RoleEntity> Roles { get; }
    DbSet<UserRoleEntity> UserRoles { get; }
    DbSet<UserLoginEntity> UserLogins { get; }
    DbSet<CategoryEntity> Categories { get; }
    DbSet<ProductEntity> Products { get; }
    DbSet<BrandEntity> Brands { get; }
    DbSet<ProductImageEntity> ProductImages { get; }
    DbSet<ProductVariantEntity> ProductVariants { get; }
    DbSet<ProductAttributeValueEntity> ProductAttributeValues { get; }
    DbSet<CartEntity> Carts { get; }
    DbSet<FavoriteEntity> Favorites { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<VerificationCode> VerificationCodes { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
