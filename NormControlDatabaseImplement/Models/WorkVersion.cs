using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class WorkVersion : IWorkVersion
    {
        public int Id { get; set; }

        public int WorkId { get; set; }
        public int? CheckedByUserId { get; set; }
        public int? RemarksId { get; set; }

        public int VersionNo { get; set; }
        public string PdfPath { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public DateTime? CheckedAt { get; set; }

        public string? FileHash { get; set; }

        public Work? Work { get; set; }
        public User? CheckedByUser { get; set; }
        public Remarks? Remarks { get; set; }
    }
}
