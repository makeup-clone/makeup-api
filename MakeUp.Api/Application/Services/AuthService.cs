using Application.Interfaces;
using Application.Mappers;
using Application.Models;
using Application.Resources;
using Domain.Constants;
using Domain.Entities;
using Domain.Entities.Identity;
using Domain.Enums;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using System.Security.Cryptography;
using System.Text;

namespace Application.Services;

public class AuthService(
    UserManager<UserEntity> userManager,
    IImageService imageService,
    UserMapper userMapper,
    IJwtTokenService jwtTokenService,
    IConfiguration configuration,
    IAppDbContext context,
    IVerificationCodeService verificationCodeService,
    IEmailTemplateService emailTemplateService,
    IEmailService emailService,
    IStringLocalizer<SharedResources> localizer) : IAuthService
{
    private async Task<string> CreateRefreshTokenAsync(long userId, CancellationToken cancellationToken = default, bool rememberMe = false)
    {
        var tokenBytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = Convert.ToBase64String(tokenBytes);
        var tokenHash = ComputeSha256Hash(rawToken);

        var refreshToken = new RefreshToken
        {
            UserId = userId,
            Token = tokenHash,
            ExpirationDate = DateTime.UtcNow.AddDays(rememberMe ? CookieConstants.RefreshTokenExpirationDays : 1),
            DateCreated = DateTime.UtcNow,
            IsPersistent = rememberMe
        };

        context.RefreshTokens.Add(refreshToken);
        await context.SaveChangesAsync(cancellationToken);

        return rawToken;
    }

    private static string ComputeSha256Hash(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }

    public async Task<AuthResponseModel> RegisterAsync(RegisterModel model, CancellationToken cancellationToken)
    {
        var existUser = await userManager.FindByEmailAsync(model.Email);
        if (existUser != null)
            throw new Exception(localizer["Auth_EmailAlreadyExists"].Value);

        string? imageName = null;
        if (model.Image is not null)
            imageName = await imageService.UploadImageAsync(model.Image, 300, 300, cancellationToken, 100);

        var user = userMapper.RegisterModelToUserEntity(model);
        user.Image = imageName is not null
            ? imageService.BuildImageUrl(imageName) 
            : imageService.GetDefaultUserImageUrl();

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            if (imageName is not null)
                imageService.DeleteImage(imageName);

            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            throw new Exception(localizer["Auth_UserCreateFailed"].Value);
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
        if (!roleResult.Succeeded)
        {
            var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
            throw new Exception(localizer["Auth_RoleAssignFailed"].Value);
        }
        
        var accessToken = await jwtTokenService.CreateTokenAsync(user);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, cancellationToken, model.RememberMe);
        return new AuthResponseModel {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        };
    }


    public async Task<AuthResponseModel> LoginAsync(LoginModel model, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user == null)
            throw new Exception(localizer["Auth_InvalidCredentials"].Value);

        var isPassValid = await userManager.CheckPasswordAsync(user, model.Password);
        if (!isPassValid)
            throw new Exception(localizer["Auth_InvalidCredentials"].Value);

        var accessToken = await jwtTokenService.CreateTokenAsync(user);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, cancellationToken, model.RememberMe);
        return new AuthResponseModel
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        };
    }


    public async Task<AuthResponseModel> GoogleLoginAsync(GoogleLoginModel model, CancellationToken cancellationToken)
    {
        var payload = await GoogleJsonWebSignature.ValidateAsync(
            model.GoogleIdToken,
            new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { configuration["GoogleAuth:ClientId"] }
            });

        if (!payload.EmailVerified)
            throw new Exception(localizer["Auth_GoogleEmailNotVerified"].Value);

        const string provider = "Google";
        var providerKey = payload.Subject;

        var user = await userManager.FindByLoginAsync(provider, providerKey);

        if (user == null)
        {
            user = await userManager.FindByEmailAsync(payload.Email);

            if (user == null)
            {
                user = userMapper.GooglePayloadToUserEntity(payload);
                user.EmailConfirmed = true; 

                var createResult = await userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new Exception(localizer["Auth_UserCreateFailed", errors].Value);
                }

                var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new Exception(localizer["Auth_RoleAssignFailed", errors].Value);
                }
            }

            var info = new UserLoginInfo(provider, providerKey, provider);
            var addLoginResult = await userManager.AddLoginAsync(user, info);
            if (!addLoginResult.Succeeded)
            {
                var errors = string.Join(", ", addLoginResult.Errors.Select(e => e.Description));
                throw new Exception(localizer["Auth_GoogleLinkFailed", errors].Value);
            }
        }

        var accessToken = await jwtTokenService.CreateTokenAsync(user);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, cancellationToken, model.RememberMe);
        return new AuthResponseModel    
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken
        };
    }

    public async Task<AuthResponseModel> RefreshTokenAsync(string? rawRefreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
            throw new UnauthorizedAccessException(localizer["Auth_RefreshTokenMissing"].Value);

        var tokenHash = ComputeSha256Hash(rawRefreshToken);

        var storedToken = await context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == tokenHash, cancellationToken);

        if (storedToken is null || storedToken.IsDeleted)
            throw new UnauthorizedAccessException(localizer["Auth_InvalidRefreshToken"].Value);

        if (storedToken.ExpirationDate <= DateTime.UtcNow)
        {
            storedToken.IsDeleted = true;
            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException(localizer["Auth_RefreshTokenExpired"].Value);
        }

        if (storedToken.User is null || storedToken.User.IsDeleted)
            throw new UnauthorizedAccessException(localizer["Auth_UserNotFoundOrInactive"].Value);

        // Позначаємо поточний refresh-токен як використаний (ротація)
        storedToken.IsDeleted = true;

        var newAccessToken = await jwtTokenService.CreateTokenAsync(storedToken.User);
        var newRefreshToken = await CreateRefreshTokenAsync(storedToken.UserId, cancellationToken, storedToken.IsPersistent);

        return new AuthResponseModel
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            IsPersistent = storedToken.IsPersistent
        };
    }

    public async Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
            return;

        var tokenHash = ComputeSha256Hash(rawRefreshToken);

        var storedToken = await context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == tokenHash && !rt.IsDeleted, cancellationToken);

        if (storedToken is null)
            return;

        storedToken.IsDeleted = true;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RequestCodeAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var user = await userManager.FindByEmailAsync(email.Trim());

        // Тихий вихід, щоб не розкривати існування акаунта
        if (user is null)
            return;

        var code = await verificationCodeService.GenerateAsync(
            user.Id,
            VerificationPurpose.PasswordReset,
            TimeSpan.FromMinutes(CodeConfiguration.ExpiresInMinutes),
            cancellationToken);

        var htmlBody = emailTemplateService.BuildPasswordResetHtml(
            code,
            CodeConfiguration.ExpiresInMinutes);

        await emailService.SendAsync(
            user.Email!,
            localizer["Auth_PasswordResetEmailSubject"].Value,
            htmlBody,
            cancellationToken);
    }

    public async Task<AuthResponseModel> ResetPasswordAsync(ResetPasswordModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Email) ||
            string.IsNullOrWhiteSpace(model.Code) ||
            string.IsNullOrWhiteSpace(model.NewPassword)) 
            throw new ArgumentException(localizer["Auth_InvalidPasswordResetData"].Value);

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || user.IsDeleted)
            throw new Exception(localizer["Auth_InvalidCodeOrEmail"].Value);

        var isValid = await verificationCodeService.VerifyAsync(
            user.Id,
            VerificationPurpose.PasswordReset,
            model.Code,
            CodeConfiguration.MaxCountAttempts,
            cancellationToken);

        if (!isValid)
            throw new Exception(localizer["Auth_InvalidOrExpiredCode"].Value);

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await userManager.ResetPasswordAsync(user, resetToken, model.NewPassword);

        if (!resetResult.Succeeded)
        {
            var errors = string.Join(", ", resetResult.Errors.Select(e => e.Description));
            throw new Exception(localizer["Auth_PasswordChangeFailed"].Value);
        }

        var accessToken = await jwtTokenService.CreateTokenAsync(user);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, cancellationToken, model.RememberMe);

        return new AuthResponseModel
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            IsPersistent = model.RememberMe
        };
    }
}
