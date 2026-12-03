namespace NormControlDataModels.Models
{
    public interface IWork : IEntity
    {
        int StudentId { get; set; }
        string Subject { get; set; }
        int Year { get; set; }
        string Status { get; set; }
        DateTime CreatedAt { get; set; }
    }
}
