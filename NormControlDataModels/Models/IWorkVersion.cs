namespace NormControlDataModels.Models
{
    public interface IWorkVersion : IEntity
    {
        int WorkId { get; set; }

        int? CheckedByUserId { get; set; }

        int? RemarksId { get; set; }

        int VersionNo { get; set; }
        string PdfPath { get; set; }
        DateTime UploadedAt { get; set; }

        DateTime? CheckedAt { get; set; }
        string? FileHash { get; set; }
    }
}
