using Application.Interfaces;
using Application.Models.Products;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers;

[Route("api/products")]
[ApiController]
public class ProductsController(IProductService productService) : Controller
{
    [HttpGet]
    public async Task<ActionResult<List<ProductItemDto>>> GetAll()
    {
        var products = await productService.GetProductsAsync();
        return Ok(products);
    }

    [HttpGet("get-by-categoryId")]
    public async Task<ActionResult<List<ProductItemDto>>> GetByCategory(int categoryId)
    {
        var products = await productService.GetProductsByCategoryAsync(categoryId);
        return Ok(products);
    }
}
