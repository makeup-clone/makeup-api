using Application.Interfaces;
using Application.Models;
using Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MakeUp.Api.Controllers;

[Route("api/auth/")]
[ApiController]
public class AuthController(IAuthService authService, ICookieService cookieService) : ControllerBase
{

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromForm] RegisterModel model, CancellationToken cancellationToken)
    {
        try
        {
            var authResponse = await authService.RegisterAsync(model, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, model.RememberMe);
            return Ok(new { message = "Реєстрація успішна" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }

    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginModel model, CancellationToken cancellationToken)
    {
        try
        {
            var authResponse = await authService.LoginAsync(model, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, model.RememberMe);
            return Ok(new { message = "Успішний вхід" });
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[CookieConstants.RefreshTokenCookieName];
        await authService.LogoutAsync(refreshToken, cancellationToken);

        cookieService.DeleteTokenCookie(Response);
        return Ok(new { message = "Успішний вихід із системи" });
    }

    [HttpPost("google-login")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginModel model, CancellationToken cancellationToken)
    {
        try
        {
            var authResponse = await authService.GoogleLoginAsync(model, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, model.RememberMe);
            return Ok(new { message = "Успішний вхід через Google" });
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpGet("profile")]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var providers = User.FindAll("providers")
            .Select(c => c.Value)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct()
            .ToArray();

        return Ok(new
        {
            id = User.FindFirstValue("id"),
            email = User.FindFirstValue("email") ?? User.FindFirstValue(ClaimTypes.Email),
            firstName = User.FindFirstValue("firstName"),
            lastName = User.FindFirstValue("lastName"),
            image = User.FindFirstValue("image"),
            createdAt = User.FindFirstValue("createdAt"),
            isEmailConfirmed = User.FindFirstValue("isEmailConfirmed"),
            roles = User.FindAll(ClaimTypes.Role).Select(r => r.Value),
            providers,
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[CookieConstants.RefreshTokenCookieName];

        try
        {
            var authResponse = await authService.RefreshTokenAsync(refreshToken, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, authResponse.IsPersistent ?? false);
            return Ok(new { message = "Токен успішно оновлено" });
        }
        catch (UnauthorizedAccessException ex)
        {
            cookieService.DeleteTokenCookie(Response);
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpGet("auth-test")]
    [Authorize]
    public async Task<IActionResult> AuthTest()
    {
        return Ok(new { message = "Користувач авторизований" });
    }

    [HttpPost("reset-password/request-code")]
    public async Task<IActionResult> RequestCode([FromBody] RequestPasswordResetCodeModel request, CancellationToken cancellationToken)
    {
        await authService.RequestCodeAsync(request.Email, cancellationToken);

        return Ok(new
        {
            message = "Якщо вказана пошта зареєстрована, код для відновлення пароля надіслано."
        });
    }

    [HttpPost("reset-password/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel request, CancellationToken cancellationToken)
    {
        try
        {
            var isReset = await authService.ResetPasswordAsync(
                request.Email,
                request.Code,
                request.NewPassword,
                cancellationToken);

            if (!isReset)
                return BadRequest(new { message = "Невірний або прострочений код відновлення." });

            return Ok(new { message = "Пароль успішно оновлено." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
