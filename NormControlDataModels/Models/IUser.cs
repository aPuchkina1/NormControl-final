namespace NormControlDataModels.Models
{
    public interface IUser : IEntity
    {
        string FullName { get; set; }
        string Login { get; set; }
        bool IsActive { get; set; }
        DateTime CreatedAt { get; set; }

        int RoleId { get; set; }

        int? MailAccountId { get; set; }
    }
}
