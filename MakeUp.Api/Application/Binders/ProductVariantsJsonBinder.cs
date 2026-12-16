using System.Text.Json;
using Application.Models.Products.Admin;
using Application.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace Application.Binders;

public class ProductVariantsJsonBinder(IStringLocalizer<SharedResources> localizer) : IModelBinder
{

    public async Task BindModelAsync(ModelBindingContext context)
    {
        var form = await context.HttpContext.Request.ReadFormAsync(
            context.HttpContext.RequestAborted);

        var values = form[context.ModelName];

        if (values.Count == 0 || string.IsNullOrWhiteSpace(values[0]))
        {
            context.Result = ModelBindingResult.Success(
                new List<ProductVariantUpsertModel>());

            return;
        }

        context.ModelState.SetModelValue(
            context.ModelName,
            new ValueProviderResult(values));


        try
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var variants = new List<ProductVariantUpsertModel>();

            foreach (var json in values)
            {
                if (string.IsNullOrWhiteSpace(json))
                    continue;

                using var document = JsonDocument.Parse(json);

                if (document.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var items =
                        JsonSerializer.Deserialize<List<ProductVariantUpsertModel>>(
                            json, options);

                    if (items is not null)
                        variants.AddRange(items);
                }
                else if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var variant =
                        document.RootElement.Deserialize<ProductVariantUpsertModel>(
                            options);

                    if (variant is not null)
                        variants.Add(variant);
                }
                else
                {
                    throw new JsonException(
                        localizer["AdminProduct_VariantsExpectedJsonObjectOrArray"].Value);
                }
            }

            context.Result = ModelBindingResult.Success(variants);
        }
        catch (JsonException)
        {
            context.ModelState.AddModelError(
                context.ModelName,
                localizer["AdminProduct_VariantsInvalidJson"].Value);
        }


        //try
        //{
        //    using var document = JsonDocument.Parse(json);

        //    var options = new JsonSerializerOptions
        //    {
        //        PropertyNameCaseInsensitive = true
        //    };

        //    List<ProductVariantUpsertModel> variants;

        //    if (document.RootElement.ValueKind == JsonValueKind.Array)
        //    {
        //        variants =
        //            JsonSerializer.Deserialize<List<ProductVariantUpsertModel>>(
        //                json, options) ?? [];
        //    }
        //    else if (document.RootElement.ValueKind == JsonValueKind.Object)
        //    {
        //        var variant =
        //            document.RootElement.Deserialize<ProductVariantUpsertModel>(
        //                options);

        //        variants = variant is null ? [] : [variant];
        //    }
        //    else
        //    {
        //        throw new JsonException(
        //            "Очікується JSON-масив або JSON-об'єкт.");
        //    }

        //    context.Result = ModelBindingResult.Success(variants);
        //}
        //catch (JsonException)
        //{
        //    context.ModelState.AddModelError(
        //        context.ModelName,
        //        "Поле Variants містить некоректний JSON.");
        //}
    }
}

public class FromJsonVariantsAttribute : ModelBinderAttribute
{
    public FromJsonVariantsAttribute()
    {
        BinderType = typeof(ProductVariantsJsonBinder);
    }
}
