using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class Work : IWork
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public int Year { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public Student? Student { get; set; }
        public ICollection<WorkVersion> Versions { get; set; } = new List<WorkVersion>();
    }
}
