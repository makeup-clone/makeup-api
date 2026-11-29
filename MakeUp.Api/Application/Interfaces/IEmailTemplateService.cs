namespace Application.Interfaces;

public interface IEmailTemplateService
{
    string BuildEmailConfirmationHtml(string code, int expiresInMinutes);
    string BuildPasswordResetHtml(string code, int expiresInMinutes);
}
