using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Pm.Application.Notifications;
using Pm.Infrastructure.Integrations;

namespace Pm.Infrastructure.Notifications;

public sealed class SmtpEmailSender(
    IRuntimeIntegrationOptions settings,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public bool IsEnabled
    {
        get
        {
            // Sync snapshot for quick checks; prefer Resolve in SendAsync.
            var opts = settings.ResolveSmtpOptionsAsync().GetAwaiter().GetResult();
            return opts.Enabled && !string.IsNullOrWhiteSpace(opts.Host);
        }
    }

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        var options = await settings.ResolveSmtpOptionsAsync(ct);
        if (!options.Enabled || string.IsNullOrWhiteSpace(options.Host) || string.IsNullOrWhiteSpace(toEmail))
            return;

        using var message = new MailMessage
        {
            From = new MailAddress(options.FromAddress, options.FromDisplayName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(toEmail);

        using var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = options.UseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrWhiteSpace(options.UserName))
            client.Credentials = new NetworkCredential(options.UserName, options.Password);

        try
        {
            await client.SendMailAsync(message, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "SMTP send failed to {Email}", toEmail);
        }
    }
}
