using Application.Interfaces;
using Application.Models;
using Application.Models.Categories;
using Domain.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers;

[Route("api/admin/categories")]
[ApiController]
[Authorize(Roles = Roles.Admin)]
public class AdminCategoriesController(
    ICategoryService categoryService,
    IValidator<CategoryCreateModel> createValidator,
    IValidator<CategoryUpdateModel> updateValidator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryModel>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await categoryService.GetCategoriesAsync(cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<CategoryModel>> GetById(long id, CancellationToken cancellationToken)
    {
        var category = await categoryService.GetCategoryByIdAsync(id, cancellationToken);
        return category is null ? NotFound(new { message = "Категорію не знайдено." }) : Ok(category);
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
    public async Task<ActionResult<CategoryModel>> Update(long id, [FromForm] CategoryUpdateModel model, CancellationToken cancellationToken)
    {
        var validation = await updateValidator.ValidateAsync(model, cancellationToken);
        if (!validation.IsValid)
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        try
        {
            var updated = await categoryService.UpdateCategoryAsync(id, model, cancellationToken);
            return updated is null ? NotFound(new { message = "Категорію не знайдено." }) : Ok(updated);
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
            return deleted ? NoContent() : NotFound(new { message = "Категорію не знайдено." });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
