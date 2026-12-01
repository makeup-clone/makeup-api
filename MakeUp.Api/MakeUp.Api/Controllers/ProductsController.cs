using Application.Interfaces;
using Application.Models.Products;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers;

[Route("api/[controller]/[action]")]
[ApiController]
public class ProductsController(IProductService productService) : Controller
{
    [HttpGet]
    public async Task<ActionResult<List<ProductItemDto>>> GetAll()
    {
        var products = await productService.GetProductsAsync();
        return Ok(products);
    }
}
