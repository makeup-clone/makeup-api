using System.Security.Claims;
using Application.Interfaces;
using Application.Models;
using Domain.Constants;
using Application.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace MakeUp.Api.Controllers;

[Route("api/auth/")]
[ApiController]
public class AuthController(IAuthService authService, 
    ICookieService cookieService,
    IStringLocalizer<SharedResources> localizer) : ControllerBase
{

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromForm] RegisterModel model, CancellationToken cancellationToken)
    {
        try
        {
            var authResponse = await authService.RegisterAsync(model, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, model.RememberMe);
            return Ok(new { message = localizer["Auth_RegisterSuccess"].Value });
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
            return Ok(new { message = localizer["Auth_LoginSuccess"].Value });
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
        return Ok(new { message = localizer["Auth_LogoutSuccess"].Value });
    }

    [HttpPost("google-login")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginModel model, CancellationToken cancellationToken)
    {
        try
        {
            var authResponse = await authService.GoogleLoginAsync(model, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, model.RememberMe);
            return Ok(new { message = localizer["Auth_GoogleLoginSuccess"].Value });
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
            return Ok(new { message = localizer["Auth_TokenRefreshed"].Value });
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
        return Ok(new { message = localizer["Auth_UserAuthorized"].Value });
    }

    [HttpPost("reset-password/request-code")]
    public async Task<IActionResult> RequestCode([FromBody] RequestPasswordResetCodeModel model, CancellationToken cancellationToken)
    {
        await authService.RequestCodeAsync(model.Email, cancellationToken);

        return Ok(new
        {
            message = localizer["Auth_PasswordResetCodeSent"].Value
        });
    }

    [HttpPost("reset-password/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel model, CancellationToken cancellationToken)
    {
        try
        {
            var authResponse = await authService.ResetPasswordAsync(model, cancellationToken);
            cookieService.SetTokenCookie(Response, authResponse.AccessToken, authResponse.RefreshToken, model.RememberMe);
            return Ok(new { message = localizer["Auth_PasswordResetSuccess"].Value });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
