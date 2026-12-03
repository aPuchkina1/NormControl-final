using NormControlContracts.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace NormControlWebApp.Models
{
    public class MailSettingsViewModel
    {
        public int? Id { get; set; }

        [Display(Name = "Почтовый сервис")]
        [Required(ErrorMessage = "Выберите почтовый сервис")]
        public int? MailProviderId { get; set; }

        [Display(Name = "Адрес электронной почты")]
        [Required(ErrorMessage = "Введите адрес электронной почты")]
        [EmailAddress(ErrorMessage = "Введите корректный адрес электронной почты")]
        public string EmailAddress { get; set; } = string.Empty;

        [Display(Name = "Пароль")]
        public string AppPassword { get; set; } = string.Empty;

        public bool IsEnabled { get; set; } = true;

        public List<MailProviderViewModel> Providers { get; set; } = new();
    }
}
