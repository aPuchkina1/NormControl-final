namespace NormControlWebApp.Models
{
    public class HomeWorkItemViewModel
    {
        public int WorkId { get; set; }
        public int StudentId { get; set; }

        public string StudentFullName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;
        public int VersionNo { get; set; }
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;

        public DateTime LastChangedAt { get; set; }
        public string LatestPdfPath { get; set; } = string.Empty;
    }
}
