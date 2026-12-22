using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace SmartCare.API.Services;

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string to, string subject, string textBody, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_configuration["Smtp:Host"])
                                && !string.IsNullOrWhiteSpace(_configuration["Smtp:FromAddress"]);

    public async Task SendAsync(string to, string subject, string textBody, CancellationToken cancellationToken)
    {
        var host = _configuration["Smtp:Host"] ?? throw new InvalidOperationException("SMTP host is missing.");
        var fromAddress = _configuration["Smtp:FromAddress"] ?? throw new InvalidOperationException("SMTP from address is missing.");
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_configuration["Smtp:FromName"] ?? "SmartCare", fromAddress));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = textBody };

        using var client = new SmtpClient();
        var port = int.TryParse(_configuration["Smtp:Port"], out var parsed) ? parsed : 587;
        var ssl = !bool.TryParse(_configuration["Smtp:EnableSsl"], out var enabled) || enabled;
        await client.ConnectAsync(host, port, ssl ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancellationToken);

        var username = _configuration["Smtp:Username"];
        var password = _configuration["Smtp:Password"] ?? "";
        if (!string.IsNullOrWhiteSpace(username))
        {
            await client.AuthenticateAsync(username, password, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
        _logger.LogInformation("Email sent to {Recipient} with subject {Subject}.", Mask(to), subject);
    }

    private static string Mask(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1)
        {
            return "***";
        }

        return email[0] + "***" + email[at..];
    }
}
