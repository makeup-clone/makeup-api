using Application.Interfaces;
using Domain.Constants;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Application.Services;

public class SmtpEmailService(IOptions<SmtpSettings> smtpOptions, ILogger<SmtpEmailService> logger) : IEmailService
{
    private readonly SmtpSettings _smtp = smtpOptions.Value;
    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_smtp.FromName, _smtp.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        message.Body = new BodyBuilder
        {
            HtmlBody = htmlBody
        }.ToMessageBody();

        using var client = new SmtpClient();

        var secureSocketOptions = _smtp.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : _smtp.StartTls
                ? SecureSocketOptions.StartTlsWhenAvailable
                : SecureSocketOptions.None;

        await client.ConnectAsync(_smtp.Host, _smtp.Port, secureSocketOptions, cancellationToken);

        if (!string.IsNullOrWhiteSpace(_smtp.Username))
        {
            await client.AuthenticateAsync(_smtp.Username, _smtp.Password, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        logger.LogInformation("Лист надіслано на адресу {ToEmail} із темою '{Subject}'", toEmail, subject);    
    }
}
