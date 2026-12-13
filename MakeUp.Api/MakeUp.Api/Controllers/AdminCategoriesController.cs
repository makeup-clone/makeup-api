using Application.Interfaces;
using Application.Models;
using Application.Models.Categories;
using Domain.Constants;
using FluentValidation;
using Application.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MakeUp.Api.Controllers;

[Route("api/admin/categories")]
[ApiController]
[Authorize(Roles = Roles.Admin)]
public class AdminCategoriesController(
    ICategoryService categoryService,
    IValidator<CategoryCreateModel> createValidator,
    IStringLocalizer<SharedResources> localizer) : ControllerBase
{
    //[HttpGet]
    //public async Task<ActionResult<List<CategoryModel>>> GetAll(CancellationToken cancellationToken)
    //{
    //    return Ok(await categoryService.GetCategoriesAsync(cancellationToken));
    //}

    [HttpGet("{id:long}")]
    public async Task<ActionResult<CategoryModel>> GetById(long id, CancellationToken cancellationToken)
    {
        var category = await categoryService.GetCategoryByIdAsync(id, cancellationToken);
        return category is null ? NotFound(new { message = localizer["AdminCategory_NotFound"].Value }) : Ok(category);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryModel>> Create([FromForm] CategoryCreateModel model, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateAsync(model, cancellationToken);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        try
        {
            var created = await categoryService.CreateCategoryAsync(model, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<CategoryModel>> Update(long id, [FromForm] CategoryCreateModel model, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateAsync(model, cancellationToken);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        try
        {
            var updated = await categoryService.UpdateCategoryAsync(id, model, cancellationToken);
            return updated is null ? NotFound(new { message = localizer["AdminCategory_NotFound"].Value }) : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await categoryService.DeleteCategoryAsync(id, cancellationToken);
            return deleted ? NoContent() : NotFound(new { message = localizer["AdminCategory_NotFound"].Value });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
