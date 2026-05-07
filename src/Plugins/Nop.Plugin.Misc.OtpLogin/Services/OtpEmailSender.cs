using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;

namespace Nop.Plugin.Misc.OtpLogin.Services;

/// <summary>
/// Dedicated SMTP configuration for the OTP login flow.
/// Read from appsettings.json under the "OtpEmail" section.
/// Independent of the nopCommerce admin email account so OTP
/// delivery survives admin email reconfiguration.
/// </summary>
public class OtpEmailOptions
{
    public bool Enabled { get; set; } = true;
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = false;
    public string Username { get; set; }
    public string Password { get; set; }
    public string FromAddress { get; set; }
    public string FromDisplayName { get; set; } = "nopCommerce OTP";
}

public interface IOtpEmailSender
{
    Task<(bool ok, string error)> SendAsync(string toEmail, string subject, string htmlBody);
    bool IsConfigured { get; }
}

public class OtpEmailSender : IOtpEmailSender
{
    private readonly OtpEmailOptions _options;
    private readonly ILogger<OtpEmailSender> _logger;

    public OtpEmailSender(OtpEmailOptions options, ILogger<OtpEmailSender> logger)
    {
        _options = options ?? new OtpEmailOptions();
        _logger = logger;
    }

    public bool IsConfigured =>
        _options.Enabled &&
        !string.IsNullOrWhiteSpace(_options.Host) &&
        !string.IsNullOrWhiteSpace(_options.Username) &&
        !string.IsNullOrWhiteSpace(_options.Password) &&
        !string.IsNullOrWhiteSpace(_options.FromAddress);

    public async Task<(bool ok, string error)> SendAsync(string toEmail, string subject, string htmlBody)
    {
        if (!IsConfigured)
            return (false, "OTP email is not configured in appsettings.json (section 'OtpEmail').");

        try
        {
            using var msg = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromDisplayName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            msg.To.Add(new MailAddress(toEmail));

            using var smtp = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.UseSsl || _options.Port == 587,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.Username, _options.Password),
                Timeout = 15000
            };

            await smtp.SendMailAsync(msg);
            _logger.LogInformation("OTP email sent to {To} via dedicated OTP SMTP {Host}:{Port}",
                toEmail, _options.Host, _options.Port);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OTP email send failed to {To}", toEmail);
            return (false, ex.Message);
        }
    }
}
