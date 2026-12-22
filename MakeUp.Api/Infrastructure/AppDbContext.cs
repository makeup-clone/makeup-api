using Application.Interfaces;
using Domain.Entities;
using Domain.Entities.Identity;
using Domain.Entities.Product;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Infrastructure;

public class AppDbContext : IdentityDbContext<
        UserEntity,
        RoleEntity,
        long,
        IdentityUserClaim<long>,
        UserRoleEntity,
        UserLoginEntity,
        IdentityRoleClaim<long>,
        IdentityUserToken<long>
    >, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
    : base(options) { }

    public DbSet<CartEntity> Carts { get; set; }
    public DbSet<BrandEntity> Brands { get; set; }
    public DbSet<ReviewEntity> Reviews { get; set; }
    public DbSet<ProductEntity> Products { get; set; }
    public DbSet<FavoriteEntity> Favorites { get; set; }
    public DbSet<CategoryEntity> Categories { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<ProductImageEntity> ProductImages { get; set; }
    public DbSet<VerificationCode> VerificationCodes { get; set; }
    public DbSet<AttributeValueEntity> AttributeValues { get; set; }
    public DbSet<ProductVariantEntity> ProductVariants { get; set; }
    public DbSet<ProductAttributeEntity> ProductAttributes { get; set; }
    public DbSet<ProductAttributeValueEntity> ProductAttributeValues { get; set; }
    public DbSet<CategoryProductAttributeEntity> CategoryProductAttributes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserRoleEntity>(ur =>
        {
            ur.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(r => r.RoleId)
                .IsRequired();

            ur.HasOne(ur => ur.User)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(u => u.UserId)
                .IsRequired();
        });

        modelBuilder.Entity<UserLoginEntity>(b =>
        {
            b.HasOne(l => l.User)
                .WithMany(u => u.UserLogins)
                .HasForeignKey(l => l.UserId)
                .IsRequired();
        });

        modelBuilder.Entity<CartEntity>(c =>
        {
            c.HasIndex(c => new { c.UserId, c.ProductId })
                .IsUnique()
                .HasFilter(ActiveRowsFilter);
        });

        modelBuilder.Entity<FavoriteEntity>(f =>
        {
            f.HasIndex(f => new { f.UserId, f.ProductId })
                .IsUnique()
                .HasFilter(ActiveRowsFilter);
        });

        modelBuilder.Entity<ReviewEntity>(r =>
        {
            r.HasOne(r => r.User)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.UserId);

            r.HasOne(r => r.Product)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.ProductId);

            r.HasOne(r => r.Parent)
                .WithMany(r => r.Replies)
                .HasForeignKey(r => r.ParentId);
        });

        modelBuilder.Entity<ProductVariantEntity>(v =>
        {
            v.HasIndex(v => new { v.ProductId, v.Sku })
                .IsUnique()
                .HasFilter(ActiveRowsFilter);
        });

        modelBuilder.Entity<ProductImageEntity>(i =>
        {
            i.HasOne(i => i.Product)
                .WithMany(p => p.ProductImages)
                .HasForeignKey(i => i.ProductId);
        });

        modelBuilder.Entity<ProductAttributeValueEntity>(av =>
        {
            av.HasKey(pav => new { pav.ProductId, pav.AttributeValueId });

            // Зв'язок без IsDeleted: прихований, якщо видалено товар або значення атрибута
            av.HasQueryFilter(pav => !pav.Product.IsDeleted && !pav.AttributeValue.IsDeleted);

            av.HasOne(av => av.Product)
                .WithMany(p => p.AttributeValues)
                .HasForeignKey(av => av.ProductId)
                .OnDelete(DeleteBehavior.SetNull);

            av.HasOne(av => av.AttributeValue)
                .WithMany(a => a.ProductAttributeValues)
                .HasForeignKey(av => av.AttributeValueId);
        });

        modelBuilder.Entity<ProductAttributeEntity>(a =>
        {
            a.HasMany(a => a.Values)
                .WithOne(av => av.ProductAttribute)
                .HasForeignKey(av => av.ProductAttributeId);
        });

        modelBuilder.Entity<BrandEntity>(b =>
        {
            b.HasMany(b => b.Products)
                .WithOne(p => p.Brand)
                .HasForeignKey(p => p.BrandId);
        });

        modelBuilder.Entity<AttributeValueEntity>(av =>
        {
            av.HasMany(av => av.ProductAttributeValues)
                .WithOne(pav => pav.AttributeValue)
                .HasForeignKey(pav => pav.AttributeValueId);

            av.HasOne(av => av.ProductAttribute)
                .WithMany(pa => pa.Values)
                .HasForeignKey(av => av.ProductAttributeId);
        });

        modelBuilder.Entity<CategoryProductAttributeEntity>(cpa =>
        {
            cpa.HasOne(cpa => cpa.Category)
                .WithMany(c => c.CategoryProductAttributes)
                .HasForeignKey(cpa => cpa.CategoryId);
            cpa.HasOne(cpa => cpa.ProductAttribute)
                .WithMany(pa => pa.CategoryProductAttributes)
                .HasForeignKey(cpa => cpa.ProductAttributeId);
        });

        modelBuilder.Entity<CategoryEntity>(c =>
        {
            c.HasMany(c => c.Children)
                .WithOne(c => c.Parent)
                .HasForeignKey(c => c.ParentId);
            c.HasMany(c => c.Products)
                .WithOne(p => p.Category)
                .HasForeignKey(p => p.CategoryId);
        });

        modelBuilder.Entity<ProductEntity>(p =>
        {
            p.HasOne(p => p.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId);
            p.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(rt => rt.Token)
                .IsUnique();

            e.HasIndex(rt => new { rt.UserId, rt.ExpirationDate });

            e.HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        ApplySoftDeleteFilters(modelBuilder);
    }

    // Унікальні індекси діють лише серед не видалених записів
    private const string ActiveRowsFilter = "\"IsDeleted\" = false";

    // Soft delete: усі сутності з IsDeleted (IEntity<long>) за замовчуванням фільтруються.
    // Щоб побачити видалені записи, використовуйте IgnoreQueryFilters().
    private static void ApplySoftDeleteFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(IEntity<long>).IsAssignableFrom(entityType.ClrType))
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Not(Expression.Property(parameter, nameof(IEntity<long>.IsDeleted)));
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        MarkDeletedAsSoftDeleted();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        MarkDeletedAsSoftDeleted();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // Remove() не видаляє рядок, а оновлює лише IsDeleted = true (інші колонки не змінюються).
    // Каскад EF спрацьовує для завантажених (tracked) залежних сутностей — вони теж позначаються видаленими.
    private void MarkDeletedAsSoftDeleted()
    {
        ChangeTracker.DetectChanges();

        foreach (var entry in ChangeTracker.Entries<IEntity<long>>().Where(e => e.State == EntityState.Deleted).ToList())
        {
            entry.State = EntityState.Unchanged;
            entry.Entity.IsDeleted = true;
            entry.Property(e => e.IsDeleted).IsModified = true;
        }
    }
}
