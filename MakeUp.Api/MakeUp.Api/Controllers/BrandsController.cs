using Application.Interfaces;
using Application.Models.Brands;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers;

[Route("api/brands")]
[ApiController]
public class BrandsController(IBrandService brandService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<BrandModel>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await brandService.GetBrandsAsync(cancellationToken));
    }
}
