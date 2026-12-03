using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class Template : ITemplate
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public int TemplateCategoryId { get; set; }

        public TemplateCategory? TemplateCategory { get; set; }
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}
