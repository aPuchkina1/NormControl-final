namespace NormControlWebApp.Models
{
    public class DocumentsSaveViewModel
    {
        public int WorkId { get; set; }
        public int WorkVersionId { get; set; }
        public int RemarksId { get; set; }
        public string ReplyText { get; set; } = string.Empty;
        public List<DocumentsCommentEditItemViewModel> Comments { get; set; } = new();
    }
}
