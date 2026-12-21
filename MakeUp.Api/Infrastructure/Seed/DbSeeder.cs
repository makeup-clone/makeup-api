using System.Text.Json;
using Application.Interfaces;
using Domain.Constants;
using Domain.Entities;
using Domain.Entities.Identity;
using Domain.Entities.Product;
using Infrastructure.Seed.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Seed;

public static class DbSeeder
{
    public static async Task SeedAllAsync(IServiceProvider serviceProvider, AppDbContext dbContext)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<RoleEntity>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<UserEntity>>();
        var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("DbSeeder");

        logger.LogInformation("Розпочато процес ініціалізації та сідування бази даних...");

        await SeedRolesAsync(roleManager, logger);
        await SeedUsersAsync(userManager, logger, serviceProvider.GetRequiredService<IImageService>());
        await SeedCategoriesAsync(dbContext, logger);
        await SeedBrandsAsync(dbContext, logger);
        await SeedProductsAsync(dbContext, logger);
        await SeedReviewsAsync(dbContext, logger);
        await SeedProductAttributesAsync(dbContext, logger);
        await SeedAttributeValuesAsync(dbContext, logger);
        await SeedProductAttributeValuesAsync(dbContext, logger);
        await SeedCategoryProductAttributesAsync(dbContext, logger);
        await SeedProductVariantsAsync(dbContext, logger);
        await SeedProductImagesAsync(dbContext, logger, serviceProvider.GetRequiredService<IImageService>());
    }
    public static async Task<T?> GetDeserializeJsonData<T>(string fileName, ILogger logger) where T : class
    {
        var domainAssembly = typeof(DbSeeder).Assembly;
        var jsonPath = $"Infrastructure.Seed.Data.{fileName}";
        using var stream = domainAssembly.GetManifestResourceStream(jsonPath);
        if (stream == null)
        {
            logger.LogError("Не вдалося знайти вбудований ресурс {JsonPath}. Перевірте назву шляху та Build Action файлу.", jsonPath);
            return null;
        }
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync();

        var data = JsonSerializer.Deserialize<T>(json);

        return data;
    }

    public static async Task SeedRolesAsync(RoleManager<RoleEntity> roleManager, ILogger logger)
    {
        if (!roleManager.Roles.Any())
        {
            foreach (var roleName in Roles.AllRoles)
            {
                var role = new RoleEntity(roleName);
                var result = await roleManager.CreateAsync(role);

                if (result.Succeeded)
                {
                    logger.LogInformation("Додали нову роль {RoleName}", roleName);
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        logger.LogError("Проблема при створенні ролі {RoleName}: {ErrorDescription}", roleName, error.Description);
                    }
                }
            }
        }
    }

    public static async Task SeedUsersAsync(UserManager<UserEntity> userManager, ILogger logger, IImageService imageService)
    {
        var users = await GetDeserializeJsonData<List<UserSeedModel>>("Users.json", logger);

        if (users == null || users.Count == 0)
        {
            logger.LogError("Не вдалося отримати список користувачів. Список дорівнює null або являється пустим");
            return;
        }

        var existingEmails = new HashSet<string>(
            await userManager.Users.Select(u => u.Email!).ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var model in users)
        {
            if (existingEmails.Contains(model.Email))
                continue;

            var user = new UserEntity
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                Image = imageService.BuildImageUrl(model.Image ?? "default-user.webp"),
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogError("Не вдалося створити користувача {Email}. Помилки: {Errors}", model.Email, errors);
                continue;
            }


            result = await userManager.AddToRolesAsync(user, model.Roles);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                logger.LogError("Не вдалося додати ролі для користувача {Email}. Помилки: {Errors}", model.Email, errors);
            }

            existingEmails.Add(model.Email);
        }
    }

    public static async Task SeedCategoriesAsync(AppDbContext dbContext, ILogger logger)
    {
        var categories = await GetDeserializeJsonData<List<CategorySeedModel>>("Categories.json", logger);

        if (categories == null || categories.Count == 0)
        {
            logger.LogError("Не вдалося отримати список категорій. Список дорівнює null або являється пустим");
            return;
        }

        // Отримуємо всі існуючі UrlSlug з бази в HashSet 
        //Використовуємо HashSet для швидкого пошуку за O(1)
        var existingSlugs = new HashSet<string>(
            await dbContext.Categories.IgnoreQueryFilters().Select(c => c.UrlSlug).ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );

        var newCategories = new List<CategoryEntity>();

        foreach (var model in categories)
        {
            ExtractNewCategoriesRecursive(model, null, existingSlugs, newCategories);
        }

        if (newCategories.Count > 0)
        {
            await dbContext.Categories.AddRangeAsync(newCategories);
            await dbContext.SaveChangesAsync();
        }
    }

    private static void ExtractNewCategoriesRecursive(
        CategorySeedModel model,
        CategoryEntity? parentEntity,
        HashSet<string> existingSlugs,
        List<CategoryEntity> newCategories)
    {
        // Якщо така категорія вже є в базі, ми її пропускаємо (або можна оновлювати, але зазвичай сідер просто пропускає)
        if (existingSlugs.Contains(model.UrlSlug))
            return;

        var category = new CategoryEntity
        {
            Name = model.Name,
            UrlSlug = model.UrlSlug,
            Priority = model.Priority,
            Parent = parentEntity
        };

        newCategories.Add(category);
        existingSlugs.Add(model.UrlSlug); // Додаємо, щоб уникнути дублікатів усередині самого JSON

        foreach (var child in model.Children)
        {
            ExtractNewCategoriesRecursive(child, category, existingSlugs, newCategories);
        }
    }

    public static async Task SeedBrandsAsync(AppDbContext dbContext, ILogger logger)
    {
        var brands = await GetDeserializeJsonData<List<BrandSeedModel>>("Brands.json", logger);

        if (brands == null || brands.Count == 0)
        {
            logger.LogError("Не вдалося отримати список брендів. Список дорівнює null або являється пустим");
            return;
        }

        var existingNames = new HashSet<string>(
            await dbContext.Brands.IgnoreQueryFilters().Select(b => b.Name).ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );
        var newBrands = new List<BrandEntity>();

        foreach (var model in brands)
        {
            if (existingNames.Contains(model.Name))
                continue;

            newBrands.Add(new BrandEntity
            {
                Name = model.Name
            });

            existingNames.Add(model.Name);
        }
        if (newBrands.Count > 0)
        {
            await dbContext.Brands.AddRangeAsync(newBrands);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedProductsAsync(AppDbContext dbContext, ILogger logger)
    {
        var products = await GetDeserializeJsonData<List<ProductSeedModel>>("Products.json", logger);

        if (products == null || products.Count == 0)
        {
            logger.LogError("Не вдалося отримати список продуктів. Список дорівнює null або являється пустим");
            return;
        }

        var existingNames = new HashSet<string>(
            await dbContext.Products.IgnoreQueryFilters().Select(b => b.Name).ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );
        var newProducts = new List<ProductEntity>();

        foreach (var model in products)
        {
            if (existingNames.Contains(model.Name))
                continue;

            newProducts.Add(new ProductEntity
            {
                Name = model.Name,
                UrlSlug = model.UrlSlug,
                AverageRating = model.AverageRating,
                ReviewsCount = model.ReviewsCount,
                BrandId = model.BrandId,
                CategoryId = model.CategoryId,
                ShortDescription = model.ShortDescription,
                Description = model.Description,
                DirectionsForUse = model.DirectionsForUse,
            });

            existingNames.Add(model.Name);
        }
        if (newProducts.Count > 0)
        {
            await dbContext.Products.AddRangeAsync(newProducts);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedReviewsAsync(AppDbContext dbContext, ILogger logger)
    {
        var reviews = await GetDeserializeJsonData<List<ReviewSeedModel>>("Reviews.json", logger);

        if (reviews == null || reviews.Count == 0)
        {
            logger.LogError("Не вдалося отримати список відгуків. Список дорівнює null або являється пустим");
            return;
        }

        var existingReviewKeys = new HashSet<string>(
            await dbContext.Reviews.IgnoreQueryFilters()
                .Select(r => $"{r.UserId}_{r.ProductId}")
                .ToListAsync()
        );
        var newReviews = new List<ReviewEntity>();

        foreach (var model in reviews)
        {
            ExtractNewReviewsRecursive(model, parentEntity: null, existingReviewKeys, newReviews);
        }

        if (newReviews.Count > 0)
        {
            await dbContext.Reviews.AddRangeAsync(newReviews);
            await dbContext.SaveChangesAsync();
        }
    }

    private static void ExtractNewReviewsRecursive(
        ReviewSeedModel model,
        ReviewEntity? parentEntity,
        HashSet<string> existingReviewKeys,
        List<ReviewEntity> newReviews)
    {
        string uniqueKey = $"{model.UserId}_{model.ProductId}";

        if (existingReviewKeys.Contains(uniqueKey))
            return;

        var review = new ReviewEntity
        {
            UserId = model.UserId,
            ProductId = model.ProductId,
            Rating = model.Rating,
            Text = model.Text,
            LikesCount = model.LikesCount,
            DislikesCount = model.DislikesCount,
            Parent = parentEntity
        };

        newReviews.Add(review);
        existingReviewKeys.Add(uniqueKey);

        foreach (var reply in model.Replies)
        {
            ExtractNewReviewsRecursive(reply, review, existingReviewKeys, newReviews);
        }
    }

    public static async Task SeedProductAttributesAsync(AppDbContext dbContext, ILogger logger)
    {
        var productAttributes = await GetDeserializeJsonData<List<ProductAttributeSeedModel>>("ProductAttributes.json", logger);

        if (productAttributes == null || productAttributes.Count == 0)
        {
            logger.LogError("Не вдалося отримати список атрибутів товару. Список дорівнює null або являється пустим");
            return;
        }

        var existingNames = new HashSet<string>(
            await dbContext.ProductAttributes.IgnoreQueryFilters().Select(p => p.Name).ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );
        var newProductAttributes = new List<ProductAttributeEntity>();

        foreach (var model in productAttributes)
        {
            if (existingNames.Contains(model.Name))
                continue;

            newProductAttributes.Add(new ProductAttributeEntity
            {
                Name = model.Name,
                Slug = model.Slug,
            });

            existingNames.Add(model.Name);
        }
        if (newProductAttributes.Count > 0)
        {
            await dbContext.ProductAttributes.AddRangeAsync(newProductAttributes);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedAttributeValuesAsync(AppDbContext dbContext, ILogger logger)
    {
        var attributeValues = await GetDeserializeJsonData<List<AttributeValueSeedModel>>("AttributeValues.json", logger);

        if (attributeValues == null || attributeValues.Count == 0)
        {
            logger.LogError("Не вдалося отримати список значень атрибутів. Список дорівнює null або являється пустим");
            return;
        }

        var existingKeys = new HashSet<string>(
            await dbContext.AttributeValues.IgnoreQueryFilters().Select(v => $"{v.ProductAttributeId}_{v.Value}").ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );
        var newAttributeValues = new List<AttributeValueEntity>();

        foreach (var model in attributeValues)
        {
            string uniqueKey = $"{model.ProductAttributeId}_{model.Value}";
            if (existingKeys.Contains(uniqueKey))
                continue;

            newAttributeValues.Add(new AttributeValueEntity
            {
                ProductAttributeId = model.ProductAttributeId,
                Value = model.Value
            });

            existingKeys.Add(uniqueKey);
        }
        if (newAttributeValues.Count > 0)
        {
            await dbContext.AttributeValues.AddRangeAsync(newAttributeValues);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedProductAttributeValuesAsync(AppDbContext dbContext, ILogger logger)
    {
        var productAttributeValues = await GetDeserializeJsonData<List<ProductAttributeValueSeedModel>>("ProductAttributeValues.json", logger);

        if (productAttributeValues == null || productAttributeValues.Count == 0)
        {
            logger.LogError("Не вдалося отримати список прив'язаних значень атрибутів. Список дорівнює null або являється пустим");
            return;
        }

        var existingKeys = new HashSet<string>(
            await dbContext.ProductAttributeValues.IgnoreQueryFilters().Select(v => $"{v.ProductId}_{v.AttributeValueId}").ToListAsync()
        );
        var newProductAttributeValues = new List<ProductAttributeValueEntity>();

        foreach (var model in productAttributeValues)
        {
            string uniqueKey = $"{model.ProductId}_{model.AttributeValueId}";
            if (existingKeys.Contains(uniqueKey))
                continue;

            newProductAttributeValues.Add(new ProductAttributeValueEntity
            {
                ProductId = model.ProductId,
                AttributeValueId = model.AttributeValueId,
            });

            existingKeys.Add(uniqueKey);
        }
        if (newProductAttributeValues.Count > 0)
        {
            await dbContext.ProductAttributeValues.AddRangeAsync(newProductAttributeValues);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedCategoryProductAttributesAsync(AppDbContext dbContext, ILogger logger)
    {
        var categoryProductAttribute = await GetDeserializeJsonData<List<CategoryProductAttributeEntity>>("CategoryProductAttributes.json", logger);

        if (categoryProductAttribute == null || categoryProductAttribute.Count == 0)
        {
            logger.LogError("Не вдалося отримати список прив'язаних значень атрибутів. Список дорівнює null або являється пустим");
            return;
        }

        var existingKeys = new HashSet<string>(
            await dbContext.CategoryProductAttributes.IgnoreQueryFilters().Select(v => $"{v.CategoryId}_{v.ProductAttributeId}").ToListAsync()
        );
        var newCategoryProductAttribute = new List<CategoryProductAttributeEntity>();

        foreach (var model in categoryProductAttribute)
        {
            string uniqueKey = $"{model.CategoryId}_{model.ProductAttributeId}";
            if (existingKeys.Contains(uniqueKey))
                continue;

            newCategoryProductAttribute.Add(new CategoryProductAttributeEntity
            {
                ProductAttributeId = model.ProductAttributeId,
                CategoryId = model.CategoryId,
            });

            existingKeys.Add(uniqueKey);
        }
        if (newCategoryProductAttribute.Count > 0)
        {
            await dbContext.CategoryProductAttributes.AddRangeAsync(newCategoryProductAttribute);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedProductVariantsAsync(AppDbContext dbContext, ILogger logger)
    {
        var productVariants = await GetDeserializeJsonData<List<ProductVariantSeedModel>>("ProductVariants.json", logger);

        if (productVariants == null || productVariants.Count == 0)
        {
            logger.LogError("Не вдалося отримати список варіантів продуктів. Список дорівнює null або являється пустим");
            return;
        }

        var existingKeys = new HashSet<string>(
            await dbContext.ProductVariants.IgnoreQueryFilters().Select(v => $"{v.ProductId}_{v.Sku}").ToListAsync(),
            StringComparer.OrdinalIgnoreCase
        );
        var newProductVariants = new List<ProductVariantEntity>();

        foreach (var model in productVariants)
        {
            string uniqueKey = $"{model.ProductId}_{model.Sku}";
            if (existingKeys.Contains(uniqueKey))
                continue;

            newProductVariants.Add(new ProductVariantEntity
            {
                ProductId = model.ProductId,
                Sku = model.Sku,
                Volume = model.Volume,
                Price = model.Price,
                OldPrice = model.OldPrice,
                Quantity = model.Quantity
            });

            existingKeys.Add(uniqueKey);
        }
        if (newProductVariants.Count > 0)
        {
            await dbContext.ProductVariants.AddRangeAsync(newProductVariants);
            await dbContext.SaveChangesAsync();
        }
    }

    public static async Task SeedProductImagesAsync(AppDbContext dbContext, ILogger logger, IImageService imageService)
    {
        var productImages = await GetDeserializeJsonData<List<ProductImageModel>>("ProductImages.json", logger);

        if (productImages == null || productImages.Count == 0)
        {
            logger.LogError("Не вдалося отримати список зображень продуктів. Список дорівнює null або являється пустим");
            return;
        }

        var existingKeys = new HashSet<string>(
            await dbContext.ProductImages
                .IgnoreQueryFilters()
                .Select(img => NormalizeImageKey(img.ProductId, img.ImageUrl, imageService))
                .ToListAsync()
        );

        var newProductImages = new List<ProductImageEntity>();

        foreach (var model in productImages)
        {
            if (string.IsNullOrWhiteSpace(model.ImageUrl))
                continue;

            string uniqueKey = NormalizeImageKey(model.ProductId, model.ImageUrl, imageService);
            if (existingKeys.Contains(uniqueKey))
                continue;

            newProductImages.Add(new ProductImageEntity
            {
                ProductId = model.ProductId,
                ImageUrl = imageService.BuildImageUrl(model.ImageUrl),
                Priority = model.Priority
            });

            existingKeys.Add(uniqueKey);
        }

        if (newProductImages.Count > 0)
        {
            await dbContext.ProductImages.AddRangeAsync(newProductImages);
            await dbContext.SaveChangesAsync();
        }
    }

    static string NormalizeImageKey(long productId, string imageUrl, IImageService imageService)
    {
        var trimmed = imageUrl.Trim();
        // Якщо в JSON передано лише назву/шлях без базового URL — будуємо так само, як при збереженні
        var fullUrl = trimmed.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : imageService.BuildImageUrl(trimmed);

        return $"{productId}_{fullUrl.TrimEnd('/').ToLowerInvariant()}";
    }
}