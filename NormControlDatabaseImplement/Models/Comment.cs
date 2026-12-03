using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class Comment : IComment
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public int? PageNumber { get; set; }

        public int? TemplateId { get; set; }
        public int RemarksId { get; set; }

        public Remarks? Remarks { get; set; }
        public Template? Template { get; set; }
    }
}
