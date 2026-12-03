using System.ComponentModel.DataAnnotations;
using NormControlContracts.ViewModels;

namespace NormControlWebApp.Models
{
    public class AdminTemplateEditViewModel
    {
        public int? Id { get; set; }

        [Display(Name = "Название шаблона")]
        [Required(ErrorMessage = "Введите название шаблона")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Текст шаблона")]
        [Required(ErrorMessage = "Введите текст шаблона")]
        public string Body { get; set; } = string.Empty;

        [Display(Name = "Категория")]
        [Required(ErrorMessage = "Выберите категорию")]
        public int? TemplateCategoryId { get; set; }

        [Display(Name = "Активен")]
        public bool IsActive { get; set; } = true;

        public List<TemplateCategoryViewModel> Categories { get; set; } = new();
    }
}