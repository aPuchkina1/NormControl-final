namespace NormControlDataModels.Models
{
    public interface IRemarks : IEntity
    {
        string Status { get; set; }
        DateTime CreatedAt { get; set; }
    }
}
