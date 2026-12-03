namespace NormControlWebApp.Models
{
    public class DocumentsHistoryItemViewModel
    {
        public int WorkVersionId { get; set; }
        public int VersionNo { get; set; }
        public string PdfPath { get; set; }
        public int RemarksId { get; set; }
        public string RemarksStatus { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public DateTime RemarksCreatedAt { get; set; }
        public List<DocumentsHistoryCommentItemViewModel> Comments { get; set; } = new();
        public bool IsPdfAvailable { get; set; }
    }
}
