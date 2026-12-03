namespace NormControlContracts.BindingModels
{
    public class TemplateBindingModel
    {
        public int? Id { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public int TemplateCategoryId { get; set; }
    }
}
