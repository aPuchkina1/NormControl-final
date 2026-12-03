namespace NormControlContracts.ViewModels
{
    public class TemplateViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public int TemplateCategoryId { get; set; }
        public string TemplateCategoryName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
