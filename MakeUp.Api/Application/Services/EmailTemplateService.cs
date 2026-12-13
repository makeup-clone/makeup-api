using System.Globalization;
using Application.Interfaces;
using Application.Resources;
using Microsoft.Extensions.Localization;

namespace Application.Services;

public class EmailTemplateService(IStringLocalizer<SharedResources> localizer) : IEmailTemplateService
{
    public string BuildEmailConfirmationHtml(string code, int expiresInMinutes)
    {
        return BuildCodeCardHtml(
            localizer["EmailTemplate_ConfirmEmail_Title"].Value,
            localizer["EmailTemplate_ConfirmEmail_Lead"].Value,
            code,
            expiresInMinutes,
            localizer["EmailTemplate_ConfirmEmail_Ignore"].Value);
    }

    public string BuildPasswordResetHtml(string code, int expiresInMinutes)
    {
        return BuildCodeCardHtml(
            localizer["EmailTemplate_PasswordReset_Title"].Value,
            localizer["EmailTemplate_PasswordReset_Lead"].Value,
            code,
            expiresInMinutes,
            localizer["EmailTemplate_PasswordReset_Ignore"].Value);
    }

    private string BuildCodeCardHtml(
        string title,
        string leadText,
        string code,
        int expiresInMinutes,
        string ignoreText)
    {

        var htmlLang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "uk" or "en"
            ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
            : localizer["EmailTemplate_HtmlLang"].Value;

        var expiresText = localizer["EmailTemplate_CodeExpiresInMinutes", expiresInMinutes].Value;
        var footerText = localizer["EmailTemplate_AutoMessageFooter"].Value;

        return
        $"""
        <!DOCTYPE html>
        <html lang="uk">
        <head>
          <meta charset="UTF-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1.0" />
          <title>{title}</title>
        </head>
        <body style="margin:3; padding:0; background-color:#f4f6f9; font-family:Arial, Helvetica, sans-serif; color:#1f2937;">
          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f4f6f9; padding:32px 16px;">
            <tr>
              <td align="center">
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:480px; background-color:#ffffff; border-radius:12px; overflow:hidden; border:1px solid #e5e7eb;">
                  <tr>
                    <td style="padding:28px 32px 12px 32px;">
                      <h1 style="margin:0 0 12px 0; font-size:20px; line-height:28px; font-weight:700; color:#111827;">
                        {title}
                      </h1>
                      <p style="margin:0; font-size:15px; line-height:22px; color:#4b5563;">
                        {leadText}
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
                        {expiresText}
                      </p>
                      <p style="margin:0; font-size:13px; line-height:20px; color:#6b7280;">
                        {ignoreText}
                      </p>
                    </td>
                  </tr>
                  <tr>
                    <td style="padding:16px 32px; background-color:#f9fafb; border-top:1px solid #e5e7eb;">
                      <p style="margin:0; font-size:12px; line-height:18px; color:#9ca3af;">
                       {footerText}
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
    }
}
