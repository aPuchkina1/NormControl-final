namespace NormControlContracts.SearchModels
{
    public class WorkVersionSearchModel
    {
        public int? WorkId { get; set; }
        public string? PdfPath { get; set; }
        public int? VersionNo { get; set; }
        public int? CheckedByUserId { get; set; }
        public bool? HasRemarks { get; set; }
    }
}
