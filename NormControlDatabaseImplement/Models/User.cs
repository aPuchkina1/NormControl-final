using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class User : IUser
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        public int RoleId { get; set; }
        public int? MailAccountId { get; set; }

        public Role? Role { get; set; }
        public MailAccount? MailAccount { get; set; }

        public ICollection<WorkVersion> CheckedVersions { get; set; } = new List<WorkVersion>();
    }
}
