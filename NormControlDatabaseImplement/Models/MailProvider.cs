using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class MailProvider : IMailProvider
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ImapHost { get; set; } = string.Empty;
        public int ImapPort { get; set; }
        public string ImapSecurity { get; set; } = string.Empty;
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; }
        public string SmtpSecurity { get; set; } = string.Empty;

        public ICollection<MailAccount> Accounts { get; set; } = new List<MailAccount>();
    }
}
