using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class TemplateCategory : ITemplateCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public ICollection<Template> Templates { get; set; } = new List<Template>();
    }
}
