namespace NormControlBusinessLogic.MailModels
{
    public class ImportedMailMessageModel
    {
        public string MessageId { get; set; } = string.Empty;

        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string BodyText { get; set; } = string.Empty;
        public DateTime Date { get; set; }

        public List<ImportedMailAttachmentModel> Attachments { get; set; } = new();
    }
}
