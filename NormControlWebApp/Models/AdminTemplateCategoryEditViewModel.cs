using System.ComponentModel.DataAnnotations;

namespace NormControlWebApp.Models
{
    public class AdminTemplateCategoryEditViewModel
    {
        public int? Id { get; set; }

        [Display(Name = "Название категории")]
        [Required(ErrorMessage = "Введите название категории")]
        public string Name { get; set; } = string.Empty;
    }
}