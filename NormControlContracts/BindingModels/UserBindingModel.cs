namespace NormControlContracts.BindingModels
{
    public class UserBindingModel
    {
        public int? Id { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;

        public int RoleId { get; set; }
        public int? MailAccountId { get; set; }

        public bool IsActive { get; set; }
    }
}
