namespace NormControlBusinessLogic.MailModels
{
    public class MailConnectionSettingsModel
    {
        public string EmailAddress { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string ImapHost { get; set; } = string.Empty;
        public int ImapPort { get; set; }
        public string ImapSecurity { get; set; } = string.Empty;

        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string SmtpSecurity { get; set; } = string.Empty;
    }
}
