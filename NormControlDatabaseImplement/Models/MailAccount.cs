using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class MailAccount : IMailAccount
    {
        public int Id { get; set; }
        public string EmailAddress { get; set; } = string.Empty;
        public string AppPasswordEnc { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public int MailProviderId { get; set; }

        public MailProvider? Provider { get; set; }
        public User? User { get; set; }
    }
}
