using Application.Interfaces;
using Application.Models;
using Application.Models.Products.Admin;
using Domain.Constants;
using FluentValidation;
using Application.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MakeUp.Api.Controllers;

[Route("api/admin/products")]
[ApiController]
[Authorize(Roles = Roles.Admin)]
public class AdminProductsController(
    IAdminProductService productService,
    IValidator<ProductUpsertModel> validator,
    IStringLocalizer<SharedResources> localizer) : ControllerBase
{
    private const long MaxRequestBytes = 120 * 1024 * 1024;

    [HttpGet]
    public async Task<ActionResult<PagedResult<AdminProductListItemModel>>> GetAll([FromQuery] AdminProductFilterModel filter, CancellationToken cancellationToken)
    {
        return Ok(await productService.GetProductsAsync(filter, cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<AdminProductModel>> GetById(long id, CancellationToken cancellationToken)
    {
        var product = await productService.GetProductByIdAsync(id, cancellationToken);
        return product is null ? NotFound(new { message = localizer["AdminProduct_NotFound"].Value }) : Ok(product);
    }

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<AdminProductModel>> Create([FromForm] ProductUpsertModel model, CancellationToken cancellationToken)
    {
        model.ExistingImageIds = [];
        var validation = await validator.ValidateAsync(model, cancellationToken);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        try
        {
            var created = await productService.CreateProductAsync(model, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<AdminProductModel>> Update(long id, [FromForm] ProductUpsertModel model, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(model, cancellationToken);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        try
        {
            var updated = await productService.UpdateProductAsync(id, model, cancellationToken);
            return updated is null ? NotFound(new { message = localizer["AdminProduct_NotFound"].Value }) : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await productService.DeleteProductAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound(new { message = localizer["AdminProduct_NotFound"].Value });
    }
}
