using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using NormControlBusinessLogic.Interfaces;

namespace NormControlBusinessLogic.Services
{
    public class AppMailSender : IAppMailSender
    {
        private readonly IMailSettingsProvider _mailSettingsProvider;

        public AppMailSender(IMailSettingsProvider mailSettingsProvider)
        {
            _mailSettingsProvider = mailSettingsProvider;
        }

        public void SendMessage(string toEmail, string subject, string body, int userId)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                throw new InvalidOperationException("Не указан адрес получателя.");

            var settings = _mailSettingsProvider.GetActiveSettings(userId);

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("NormControl", settings.EmailAddress));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new TextPart("plain")
            {
                Text = body
            };

            using var smtpClient = new SmtpClient();
            smtpClient.CheckCertificateRevocation = false;
            smtpClient.Connect(
                settings.SmtpHost,
                settings.SmtpPort,
                GetSecureSocketOptions(settings.SmtpSecurity));
            smtpClient.Authenticate(settings.EmailAddress, settings.Password);
            smtpClient.Send(message);
            smtpClient.Disconnect(true);
        }

        private static SecureSocketOptions GetSecureSocketOptions(string? security)
        {
            return security?.Trim().ToLower() switch
            {
                "ssl" => SecureSocketOptions.SslOnConnect,
                "sslonconnect" => SecureSocketOptions.SslOnConnect,
                "starttls" => SecureSocketOptions.StartTls,
                "starttlswhenavailable" => SecureSocketOptions.StartTlsWhenAvailable,
                "auto" => SecureSocketOptions.Auto,
                _ => SecureSocketOptions.SslOnConnect
            };
        }
    }
}
