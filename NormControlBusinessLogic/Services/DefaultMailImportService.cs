using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;
using NormControlBusinessLogic.Configs;
using NormControlBusinessLogic.Interfaces;
using NormControlBusinessLogic.MailModels;

namespace NormControlBusinessLogic.Services
{
    public class DefaultMailImportService : IMailImportService
    {
        private readonly IMailSettingsProvider _mailSettingsProvider;
        private readonly MailImportSettings _mailImportSettings;

        public DefaultMailImportService(
            IMailSettingsProvider mailSettingsProvider,
            Microsoft.Extensions.Options.IOptions<MailImportSettings> mailImportSettings)
        {
            _mailSettingsProvider = mailSettingsProvider;
            _mailImportSettings = mailImportSettings.Value;
        }

        public List<ImportedMailMessageModel> LoadMessages(int userId)
        {
            var result = new List<ImportedMailMessageModel>();
            var settings = _mailSettingsProvider.GetActiveSettings(userId);

            using var client = new ImapClient();
            client.CheckCertificateRevocation = false;

            client.Connect(
                settings.ImapHost,
                settings.ImapPort,
                GetSecureSocketOptions(settings.ImapSecurity));

            client.Authenticate(settings.EmailAddress, settings.Password);

            var inbox = client.Inbox;
            inbox.Open(FolderAccess.ReadOnly);

            var allUids = inbox.Search(SearchQuery.All);
            var takeCount = _mailImportSettings.MaxMessagesToRead > 0
                ? _mailImportSettings.MaxMessagesToRead
                : 50;
            var lastUids = allUids.TakeLast(takeCount).ToList();

            if (lastUids.Count == 0)
            {
                client.Disconnect(true);
                return result;
            }

            var summaries = inbox.Fetch(
                lastUids,
                MessageSummaryItems.Envelope |
                MessageSummaryItems.UniqueId |
                MessageSummaryItems.BodyStructure |
                MessageSummaryItems.InternalDate);

            foreach (var summary in summaries)
            {
                var message = inbox.GetMessage(summary.UniqueId);

                var subject = message.Subject ?? string.Empty;
                var codeWord = _mailImportSettings.CodeWord?.Trim() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(codeWord) &&
                    !subject.Contains(codeWord, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var model = new ImportedMailMessageModel
                {
                    MessageId = message.MessageId ?? string.Empty,
                    FromEmail = message.From.Mailboxes.FirstOrDefault()?.Address ?? string.Empty,
                    FromName = message.From.Mailboxes.FirstOrDefault()?.Name ?? string.Empty,
                    Subject = subject,
                    BodyText = GetTextBody(message),
                    Date = message.Date != DateTimeOffset.MinValue
                        ? message.Date.LocalDateTime
                        : DateTime.Now,
                    Attachments = GetPdfAttachments(message)
                };

                result.Add(model);
            }

            client.Disconnect(true);
            return result;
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

        private static string GetTextBody(MimeMessage message)
        {
            if (!string.IsNullOrWhiteSpace(message.TextBody))
                return message.TextBody;

            if (!string.IsNullOrWhiteSpace(message.HtmlBody))
                return message.HtmlBody;

            return string.Empty;
        }

        private static List<ImportedMailAttachmentModel> GetPdfAttachments(MimeMessage message)
        {
            var result = new List<ImportedMailAttachmentModel>();

            foreach (var attachment in message.Attachments)
            {
                if (attachment is not MimePart part)
                    continue;

                var fileName = part.FileName ?? "document.pdf";
                if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    continue;

                using var stream = new MemoryStream();
                part.Content.DecodeTo(stream);

                result.Add(new ImportedMailAttachmentModel
                {
                    FileName = fileName,
                    Content = stream.ToArray()
                });
            }

            return result;
        }
    }
}
