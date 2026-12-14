using Application.Interfaces;
using Application.Resources;
using Domain.Constants;
using Domain.Entities.Identity;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace Application.Services;

public class EmailVerificationService(
    UserManager<UserEntity> userManager,
    IVerificationCodeService verificationCodeService,
    IEmailService emailService,
    IEmailTemplateService emailTemplateService,
    IStringLocalizer<SharedResources> localizer) : IEmailVerificationService
{
    public async Task RequestCodeAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        var user = await userManager.FindByEmailAsync(email.Trim());

        // Тихий вихід, щоб не розкривати існування акаунта та стан підтвердження пошти
        if (user is null || await userManager.IsEmailConfirmedAsync(user))
            return;

        var code = await verificationCodeService.GenerateAsync(
            user.Id,
            VerificationPurpose.EmailConfirmation,
            TimeSpan.FromMinutes(CodeConfiguration.ExpiresInMinutes),
            cancellationToken);

        var htmlBody = emailTemplateService.BuildEmailConfirmationHtml(code, CodeConfiguration.ExpiresInMinutes);

        await emailService.SendAsync(
            user.Email!,
            localizer["EmailVerification_EmailSubject"].Value,
            htmlBody,
            cancellationToken);
    }

    public async Task<bool> ConfirmCodeAsync(
    string email,
    string code,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
            return false;

        var user = await userManager.FindByEmailAsync(email.Trim());

        if (user is null)
            return false;

        if (await userManager.IsEmailConfirmedAsync(user))
            return true;

        var isValid = await verificationCodeService.VerifyAsync(
            user.Id,
            VerificationPurpose.EmailConfirmation,
            code,
            CodeConfiguration.MaxCountAttempts,
            cancellationToken);

        if (!isValid)
            return false;

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var confirmResult = await userManager.ConfirmEmailAsync(user, token);

        if (!confirmResult.Succeeded)
            throw new InvalidOperationException("Не вдалося оновити статус підтвердження пошти користувача.");

        return true;
    }
}
