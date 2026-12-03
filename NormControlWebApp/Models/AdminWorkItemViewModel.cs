namespace NormControlWebApp.Models
{
    public class AdminWorkItemViewModel
    {
        public int WorkId { get; set; }
        public int StudentId { get; set; }
        public int WorkVersionId { get; set; }

        public string StudentFullName { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;

        public int VersionNo { get; set; }
        public string PdfPath { get; set; } = string.Empty;
        public bool IsPdfAvailable { get; set; }

        public int? CheckedByUserId { get; set; }
        public string TeacherFullName { get; set; } = string.Empty;

        public DateTime UploadedAt { get; set; }
    }
}