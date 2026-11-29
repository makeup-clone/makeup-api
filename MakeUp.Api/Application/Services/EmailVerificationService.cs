using Application.Interfaces;
using Domain.Entities.Identity;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Application.Services;

public class EmailVerificationService(
    UserManager<UserEntity> userManager,
    IVerificationCodeService verificationCodeService,
    IEmailService emailService) : IEmailVerificationService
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
            TimeSpan.FromMinutes(15),
            cancellationToken);

        var htmlBody = $"""
            <!DOCTYPE html>
            <html lang="uk">
            <head>
              <meta charset="UTF-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <title>Код підтвердження пошти</title>
            </head>
            <body style="margin:0; padding:0; background-color:#f4f6f9; font-family:Arial, Helvetica, sans-serif; color:#1f2937;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f4f6f9; padding:32px 16px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:480px; background-color:#ffffff; border-radius:12px; overflow:hidden; border:1px solid #e5e7eb;">
                      <tr>
                        <td style="padding:28px 32px 12px 32px;">
                          <h1 style="margin:0 0 12px 0; font-size:20px; line-height:28px; font-weight:700; color:#111827;">
                            Підтвердження електронної пошти
                          </h1>
                          <p style="margin:0; font-size:15px; line-height:22px; color:#4b5563;">
                            Використайте цей одноразовий код, щоб підтвердити вашу адресу електронної пошти:
                          </p>
                        </td>
                      </tr>

                      <tr>
                        <td align="center" style="padding:20px 32px;">
                          <div style="display:inline-block; padding:14px 28px; background-color:#f3f4f6; border:1px solid #d1d5db; border-radius:10px; font-size:32px; line-height:38px; font-weight:700; letter-spacing:8px; color:#111827; font-family:'Courier New', Courier, monospace;">
                            {code}
                          </div>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding:0 32px 24px 32px;">
                          <p style="margin:0 0 10px 0; font-size:14px; line-height:20px; color:#4b5563;">
                            Код дійсний протягом <strong>15 хвилин</strong>.
                          </p>
                          <p style="margin:0; font-size:13px; line-height:20px; color:#6b7280;">
                            Якщо ви не запитували цей код, просто проігноруйте лист — ваш акаунт залишається в безпеці.
                          </p>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding:16px 32px; background-color:#f9fafb; border-top:1px solid #e5e7eb;">
                          <p style="margin:0; font-size:12px; line-height:18px; color:#9ca3af;">
                            Це автоматичне повідомлення, відповідати на нього не потрібно.
                          </p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        await emailService.SendAsync(
            user.Email!,
            "Код підтвердження пошти",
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
            5,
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
