using NormControlContracts.ViewModels;

namespace NormControlWebApp.Models
{
    public class DocumentsPageViewModel
    {
        public int WorkId { get; set; }
        public int WorkVersionId { get; set; }
        public int VersionNo { get; set; }
        public int StudentId { get; set; }
        public int RemarksId { get; set; }

        public string StudentFullName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;

        public string PdfPath { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public bool IsEditingBlocked { get; set; }
        public string EditingBlockedMessage { get; set; } = string.Empty;

        public List<DocumentsCommentEditItemViewModel> Comments { get; set; } = new();
        public List<TemplateViewModel> Templates { get; set; } = new();
        public List<DocumentsHistoryItemViewModel> History { get; set; } = new();

        public string ReplyText { get; set; } = string.Empty;

        public bool IsMailServiceAvailable { get; set; }
        public string MailServiceUnavailableMessage { get; set; } = string.Empty;
    }
}
