namespace NormControlContracts.SearchModels
{
    public class MailAccountSearchModel
    {
        public string? EmailAddress { get; set; }
        public int? MailProviderId { get; set; }
        public bool? IsEnabled { get; set; }
        public int? UserId { get; set; }
    }
}
