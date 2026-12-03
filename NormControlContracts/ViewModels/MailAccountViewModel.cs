namespace NormControlContracts.ViewModels
{
    public class MailAccountViewModel
    {
        public int Id { get; set; }

        public string EmailAddress { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }

        public int MailProviderId { get; set; }
        public string MailProviderName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
