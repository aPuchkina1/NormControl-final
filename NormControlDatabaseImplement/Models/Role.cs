using NormControlDataModels.Models;

namespace NormControlDatabaseImplement.Models
{
    public class Role : IRole
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
