using Application.Interfaces;
using Application.Models.Products;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers;

[Route("api/products")]
[ApiController]
public class ProductsController(IProductService productService) : Controller
{
    [HttpGet]
    public async Task<ActionResult<List<ProductItemDto>>> GetAll([FromQuery] ProductFilterModel filter)
    {
        var products = await productService.GetProductsAsync(filter);
        return Ok(products);
    }
}
