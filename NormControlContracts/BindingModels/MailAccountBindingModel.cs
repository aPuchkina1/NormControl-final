namespace NormControlContracts.BindingModels
{
    public class MailAccountBindingModel
    {
        public int? Id { get; set; }

        public string EmailAddress { get; set; } = string.Empty;
        public string AppPasswordEnc { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }

        public int MailProviderId { get; set; }
    }
}
