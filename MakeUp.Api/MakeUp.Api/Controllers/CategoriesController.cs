using Application.Interfaces;
using Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers;

[Route("api/categories")]
[ApiController]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryModel>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await categoryService.GetCategoriesAsync(cancellationToken));
    }
}
