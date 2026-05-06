using BookMyCab.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;

namespace BookMyCab.Infrastructure.Services;

public class EmailService(IConfiguration config) : IEmailService
{
    public async Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        var s = config.GetSection("EmailSettings");
        var host = s["Host"] ?? "smtp.gmail.com";
        var port = int.Parse(s["Port"] ?? "587");
        var senderEmail = s["SenderEmail"] ?? "";
        var senderName = s["SenderName"] ?? "BookMyCab";
        var password = s["Password"] ?? "";
        var enableSsl = bool.Parse(s["EnableSsl"] ?? "true");

        using var client = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(senderEmail, password),
            EnableSsl = enableSsl
        };

        var mail = new MailMessage
        {
            From = new MailAddress(senderEmail, senderName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        mail.To.Add(to);

        await client.SendMailAsync(mail);
    }
}
