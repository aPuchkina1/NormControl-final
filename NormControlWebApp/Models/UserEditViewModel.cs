using System.ComponentModel.DataAnnotations;

namespace NormControlWebApp.Models
{
    public class UserEditViewModel
    {
        public int? Id { get; set; }

        [Display(Name = "Логин lk.ulstu")]
        [Required(ErrorMessage = "Введите логин")]
        public string Login { get; set; } = string.Empty;

        [Display(Name = "ФИО преподавателя")]
        [Required(ErrorMessage = "Введите ФИО")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Роль")]
        [Required(ErrorMessage = "Выберите роль")]
        public int? RoleId { get; set; }

        [Display(Name = "Активен")]
        public bool IsActive { get; set; } = true;
    }
}