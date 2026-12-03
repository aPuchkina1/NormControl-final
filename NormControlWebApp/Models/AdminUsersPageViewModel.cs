using NormControlContracts.ViewModels;

namespace NormControlWebApp.Models
{
    public class AdminUsersPageViewModel
    {
        public List<UserViewModel> Users { get; set; } = new();
        public List<RoleViewModel> Roles { get; set; } = new();

        public UserEditViewModel Form { get; set; } = new();
        public int? SelectedUserId { get; set; }

        public string SearchText { get; set; } = string.Empty;
        public string StatusFilter { get; set; } = "All";
        public string RoleFilter { get; set; } = "All";
        public string? SortOrder { get; set; }
    }
}