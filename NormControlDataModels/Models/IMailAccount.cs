namespace NormControlDataModels.Models
{
    public interface IMailAccount : IEntity
    {
        string EmailAddress { get; set; }
        string AppPasswordEnc { get; set; }
        bool IsEnabled { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime? UpdatedAt { get; set; }

        int MailProviderId { get; set; }
    }
}
