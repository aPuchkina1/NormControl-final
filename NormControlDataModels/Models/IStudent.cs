namespace NormControlDataModels.Models
{
    public interface IStudent : IEntity
    {
        string FullName { get; set; }
        string GroupName { get; set; }
        string Email { get; set; }
    }
}
