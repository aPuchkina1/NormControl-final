namespace NormControlContracts.ViewModels
{
    public class UserViewModel
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;

        public int? MailAccountId { get; set; }
        public string? MailAccountEmailAddress { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
