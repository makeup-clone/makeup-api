using Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MakeUp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SmtpTestController(IEmailService smtpService) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> SmtpTest()
        {
            var toEmail = "";
            var subject = "Test SMTP";
            var htmlBody = "<p>Перевірка відправки</p>";

            try
            {
                await smtpService.SendAsync(toEmail, subject, htmlBody);
                return Ok("Лист успішно надіслано.");
            }
            catch (Exception ex)
            {
                return BadRequest($"При відправці листа виникла попилка: {ex.Message}");
            }
        }
    }
}
