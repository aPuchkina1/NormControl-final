using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class Remarks : IRemarks
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public WorkVersion? WorkVersion { get; set; }
    }
}
