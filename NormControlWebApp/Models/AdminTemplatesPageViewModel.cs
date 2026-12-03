using NormControlContracts.ViewModels;

namespace NormControlWebApp.Models
{
    public class AdminTemplatesPageViewModel
    {
        public List<TemplateCategoryViewModel> Categories { get; set; } = new();
        public List<TemplateViewModel> Templates { get; set; } = new();

        public AdminTemplateCategoryEditViewModel CategoryForm { get; set; } = new();
        public AdminTemplateEditViewModel TemplateForm { get; set; } = new();

        public int? SelectedTemplateId { get; set; }
        public string SelectedTemplateTitle { get; set; } = string.Empty;
        public string SelectedTemplateBody { get; set; } = string.Empty;
        public string SelectedTemplateCategoryName { get; set; } = string.Empty;
        public bool SelectedTemplateIsActive { get; set; }
    }
}