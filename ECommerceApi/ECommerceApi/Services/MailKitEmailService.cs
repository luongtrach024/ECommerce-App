// ECommerceApi/Services/MailKitEmailService.cs
using ECommerceApi.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Threading.Tasks;

namespace ECommerceApi.Services
{
    public class MailKitEmailService : IEmailService
    {
        private readonly MailSettings _mailSettings;

        // Inject MailSettings đã được cấu hình trong Program.cs
        public MailKitEmailService(IOptions<MailSettings> mailSettings)
        {
            _mailSettings = mailSettings.Value;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlContent)
        {
            var email = new MimeMessage();
            email.Sender = new MailboxAddress(_mailSettings.DisplayName, _mailSettings.Mail);
            email.From.Add(new MailboxAddress(_mailSettings.DisplayName, _mailSettings.Mail));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = subject;

            var builder = new BodyBuilder();
            builder.HtmlBody = htmlContent;
            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            // Kết nối tới SMTP server của Gmail
            await smtp.ConnectAsync(_mailSettings.Host, _mailSettings.Port, SecureSocketOptions.StartTls);
            // Xác thực bằng email và mật khẩu ứng dụng
            await smtp.AuthenticateAsync(_mailSettings.Mail, _mailSettings.Password);
            // Gửi email
            await smtp.SendAsync(email);
            // Ngắt kết nối
            await smtp.DisconnectAsync(true);
        }
    }
}
