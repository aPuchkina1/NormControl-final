namespace NormControlContracts.ViewModels
{
    public class RemarksViewModel
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public List<CommentViewModel> Comments { get; set; } = new();
    }
}
