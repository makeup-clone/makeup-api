using Application.Interfaces;
using Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers
{
    [Route("api/auth/")]
    [ApiController]
    public class EmailVerificationController(IEmailVerificationService emailVerificationService) : ControllerBase
    {
        [HttpPost("request-code")]
        public async Task<IActionResult> RequestCode([FromBody] EmailVerificationCodeModel model, CancellationToken cancellationToken)
        {
            await emailVerificationService.RequestCodeAsync(model.Email, cancellationToken);

            return Ok(new
            {
                message = "Якщо вказана пошта зареєстрована та ще не підтверджена, код надіслано."
            });
        }

        [HttpPost("confirm-code")]
        public async Task<IActionResult> ConfirmCode([FromBody] ConfirmEmailCodeModel model, CancellationToken cancellationToken)
        {
            var isConfirmed = await emailVerificationService.ConfirmCodeAsync(
                model.Email,
                model.Code,
                cancellationToken);

            if (!isConfirmed)
                return BadRequest(new { message = "Невірний або прострочений код підтвердження." });

            return Ok(new { message = "Електронну пошту успішно підтверджено." });
        }
    }
}
