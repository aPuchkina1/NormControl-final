namespace NormControlDataModels.Models
{
    public interface IComment : IEntity
    {
        string Text { get; set; }
        int? PageNumber { get; set; }

        int? TemplateId { get; set; }
        int RemarksId { get; set; }
    }
}
