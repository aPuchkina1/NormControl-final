namespace NormControlContracts.ViewModels
{
    public class WorkViewModel
    {
        public int Id { get; set; }

        public int StudentId { get; set; }
        public string StudentFullName { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}
