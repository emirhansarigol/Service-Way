using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

// Arayüzümüz
public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}

// Somut Sınıfımız
public class SmtpEmailService : IEmailService
{
    private readonly IConfiguration _config;

    public SmtpEmailService(IConfiguration config)
    {
        _config = config;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // appsettings.json'dan mail ayarlarımızı çekiyoruz
        var host = _config["Smtp:Host"];
        var port = int.Parse(_config["Smtp:Port"]!);
        var username = _config["Smtp:Username"];
        var password = _config["Smtp:Password"];

        using var smtpClient = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(username, password),
            EnableSsl = true
        };

        var mailMessage = new MailMessage
        {
            From = new MailAddress(username!),
            Subject = subject,
            Body = body,
            IsBodyHtml = false // İstersen true yapıp HTML mail de atabilirsin
        };
        
        mailMessage.To.Add(to);

        await smtpClient.SendMailAsync(mailMessage);
    }
}