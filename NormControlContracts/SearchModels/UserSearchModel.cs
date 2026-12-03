namespace NormControlContracts.SearchModels
{
    public class UserSearchModel
    {
        public string? FullName { get; set; }
        public string? Login { get; set; }

        public int? RoleId { get; set; }
        public bool? IsActive { get; set; }
    }
}
