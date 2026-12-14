using Application.Interfaces;
using Application.Models;
using Application.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MakeUp.Api.Controllers
{
    [Route("api/auth/")]
    [ApiController]
    public class EmailVerificationController(IEmailVerificationService emailVerificationService,
        IStringLocalizer<SharedResources> localizer) : ControllerBase
    {
        [HttpPost("request-code")]
        public async Task<IActionResult> RequestCode([FromBody] EmailVerificationCodeModel model, CancellationToken cancellationToken)
        {
            await emailVerificationService.RequestCodeAsync(model.Email, cancellationToken);

            return Ok(new
            {
                message = localizer["EmailVerification_CodeSentIfEligible"].Value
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
                return BadRequest(new { message = localizer["EmailVerification_InvalidOrExpiredCode"].Value });

            return Ok(new { message = localizer["EmailVerification_ConfirmedSuccess"].Value });
        }
    }
}
