namespace NormControlDataModels.Models
{
    public interface IMailProvider : IEntity
    {
        string Name { get; set; }
        string ImapHost { get; set; }
        int ImapPort { get; set; }
        string ImapSecurity { get; set; }
        string SmtpHost { get; set; }
        int SmtpPort { get; set; }
        string SmtpSecurity { get; set; }
    }
}
