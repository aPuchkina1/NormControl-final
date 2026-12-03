namespace NormControlDataModels.Models
{
    public interface ITemplate : IEntity
    {
        string Title { get; set; }
        string Body { get; set; }
        bool IsActive { get; set; }
        DateTime CreatedAt { get; set; }
        DateTime UpdatedAt { get; set; }

        int TemplateCategoryId { get; set; }
    }
}
