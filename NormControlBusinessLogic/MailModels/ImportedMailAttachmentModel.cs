namespace NormControlBusinessLogic.MailModels
{
    public class ImportedMailAttachmentModel
    {
        public string FileName { get; set; } = string.Empty;
        public byte[] Content { get; set; } = Array.Empty<byte>();
    }
}
