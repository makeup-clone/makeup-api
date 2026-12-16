using Application.Interfaces;
using Application.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MakeUp.Api.Controllers;

[Route("api/[controller]/[action]")]
[ApiController]
public class TestImageController(IImageService imageService, 
    IStringLocalizer<SharedResources> localizer) : ControllerBase
{
    /// <summary>
    /// Завантаження та ресайз зображення
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(localizer["TestImage_FileNotSelected"].Value);
        }

        try
        {
            int maxWidth = 1200;
            int maxHeight = 1200;

            var fileName = await imageService.UploadImageAsync(file, maxWidth, maxHeight, cancellationToken);

            return Ok(new
            {
                Message = localizer["TestImage_UploadedWebpSuccess"].Value,
                FileName = fileName
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (OperationCanceledException)
        {
            return StatusCode(499, localizer["TestImage_RequestCancelled"].Value);
        }
    }

    /// <summary>
    /// Видалення зображення за назвою файлу
    /// </summary>
    [HttpDelete]
    public IActionResult Delete(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return BadRequest(localizer["TestImage_FileNameNotSpecified"].Value);
        }

        if (imageService.DeleteImage(fileName))
            return Ok(new { Message = localizer["TestImage_DeleteSuccess"].Value });
        else return BadRequest(localizer["TestImage_FileNotFoundOrAlreadyDeleted"].Value);
    }
}
