using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class Student : IStudent
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public Work? Work { get; set; }
    }
}
