namespace NormControlContracts.ViewModels
{
    public class WorkVersionViewModel
    {
        public int Id { get; set; }
        public int WorkId { get; set; }

        public int VersionNo { get; set; }
        public string PdfPath { get; set; } = string.Empty;

        public int? CheckedByUserId { get; set; }
        public DateTime UploadedAt { get; set; }
        public DateTime? CheckedAt { get; set; }

        public int? RemarksId { get; set; }
        public string? FileHash { get; set; }
    }
}
