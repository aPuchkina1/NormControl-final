namespace NormControlContracts.BindingModels
{
    public class WorkVersionBindingModel
    {
        public int? Id { get; set; }

        public int WorkId { get; set; }
        public int? CheckedByUserId { get; set; }
        public int? RemarksId { get; set; }

        public int VersionNo { get; set; }
        public string PdfPath { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public DateTime? CheckedAt { get; set; }

        public string? FileHash { get; set; }
    }
}
