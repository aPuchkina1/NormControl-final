namespace NormControlContracts.ViewModels
{
    public class CommentViewModel
    {
        public int Id { get; set; }

        public string Text { get; set; } = string.Empty;
        public int PageNumber { get; set; }

        public int RemarksId { get; set; }

        public int? TemplateId { get; set; }
        public string? TemplateTitle { get; set; }
    }
}
