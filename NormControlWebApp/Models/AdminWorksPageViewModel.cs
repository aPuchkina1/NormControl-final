using NormControlContracts.ViewModels;

namespace NormControlWebApp.Models
{
    public class AdminWorksPageViewModel
    {
        public List<AdminWorkItemViewModel> Works { get; set; } = new();

        public string SearchText { get; set; } = string.Empty;
        public string StatusFilter { get; set; } = "All";
        public int? YearFilter { get; set; }
        public int? TeacherIdFilter { get; set; }
        public string SortOrder { get; set; } = "date_desc";

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        public List<string> Statuses { get; set; } = new();
        public List<int> Years { get; set; } = new();
        public List<UserViewModel> Teachers { get; set; } = new();
    }
}