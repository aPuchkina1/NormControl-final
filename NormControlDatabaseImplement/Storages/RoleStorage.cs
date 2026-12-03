using Microsoft.EntityFrameworkCore;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class RoleStorage : IRoleStorage
    {
        private readonly NormControlDbContext _context;

        public RoleStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<RoleViewModel> GetFullList()
        {
            return _context.Roles
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new RoleViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToList();
        }

        public RoleViewModel? GetElement(int id)
        {
            return _context.Roles
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new RoleViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .FirstOrDefault();
        }

        public RoleViewModel? GetElementByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var normalizedName = name.Trim();

            return _context.Roles
                .AsNoTracking()
                .Where(x => x.Name == normalizedName)
                .Select(x => new RoleViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .FirstOrDefault();
        }
    }
}