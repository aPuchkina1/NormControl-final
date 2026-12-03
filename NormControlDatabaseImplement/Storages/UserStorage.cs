using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NormControlDatabaseImplement.Storages
{
    public class UserStorage : IUserStorage
    {
        private readonly NormControlDbContext _context;

        public UserStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<UserViewModel> GetFullList()
        {
            return _context.Users
                .AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.MailAccount)
                .OrderBy(x => x.FullName)
                .Select(x => new UserViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Login = x.Login,
                    IsActive = x.IsActive,
                    RoleId = x.RoleId,
                    RoleName = x.Role != null ? x.Role.Name : string.Empty,
                    MailAccountId = x.MailAccountId,
                    MailAccountEmailAddress = x.MailAccount != null ? x.MailAccount.EmailAddress : null,
                    CreatedAt = x.CreatedAt
                })
                .ToList();
        }

        public List<UserViewModel> GetFilteredList(UserSearchModel model)
        {
            var query = _context.Users
                .AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.MailAccount)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(model.FullName))
            {
                var name = model.FullName.Trim();
                query = query.Where(x => x.FullName.Contains(name));
            }

            if (!string.IsNullOrWhiteSpace(model.Login))
            {
                var login = model.Login.Trim();
                query = query.Where(x => x.Login.Contains(login));
            }

            if (model.RoleId.HasValue)
                query = query.Where(x => x.RoleId == model.RoleId.Value);

            if (model.IsActive.HasValue)
                query = query.Where(x => x.IsActive == model.IsActive.Value);

            return query
                .OrderBy(x => x.FullName)
                .Select(x => new UserViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Login = x.Login,
                    IsActive = x.IsActive,
                    RoleId = x.RoleId,
                    RoleName = x.Role != null ? x.Role.Name : string.Empty,
                    MailAccountId = x.MailAccountId,
                    MailAccountEmailAddress = x.MailAccount != null ? x.MailAccount.EmailAddress : null,
                    CreatedAt = x.CreatedAt
                })
                .ToList();
        }

        public UserViewModel? GetElement(int id)
        {
            return _context.Users
                .AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.MailAccount)
                .Where(x => x.Id == id)
                .Select(x => new UserViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Login = x.Login,
                    IsActive = x.IsActive,
                    RoleId = x.RoleId,
                    RoleName = x.Role != null ? x.Role.Name : string.Empty,
                    MailAccountId = x.MailAccountId,
                    MailAccountEmailAddress = x.MailAccount != null ? x.MailAccount.EmailAddress : null,
                    CreatedAt = x.CreatedAt
                })
                .FirstOrDefault();
        }

        public UserViewModel? GetElementByLogin(string login)
        {
            if (string.IsNullOrWhiteSpace(login))
                return null;

            var normalizedLogin = login.Trim();

            return _context.Users
                .AsNoTracking()
                .Include(x => x.Role)
                .Include(x => x.MailAccount)
                .Where(x => x.Login == normalizedLogin)
                .Select(x => new UserViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    Login = x.Login,
                    IsActive = x.IsActive,
                    RoleId = x.RoleId,
                    RoleName = x.Role != null ? x.Role.Name : string.Empty,
                    MailAccountId = x.MailAccountId,
                    MailAccountEmailAddress = x.MailAccount != null ? x.MailAccount.EmailAddress : null,
                    CreatedAt = x.CreatedAt
                })
                .FirstOrDefault();
        }

        public int GetActiveUsersCountByRole(int roleId)
        {
            return _context.Users
                .Where(x => x.IsActive && x.RoleId == roleId)
                .Count();
        }

        public void Insert(UserBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("FullName is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Login))
                throw new ArgumentException("Login is required", nameof(model));

            var entity = new Models.User
            {
                FullName = model.FullName.Trim(),
                Login = model.Login.Trim(),
                RoleId = model.RoleId,
                MailAccountId = model.MailAccountId,
                IsActive = model.IsActive,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(entity);
            _context.SaveChanges();
        }

        public void Update(UserBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("FullName is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Login))
                throw new ArgumentException("Login is required", nameof(model));

            var entity = _context.Users.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("User not found");

            entity.FullName = model.FullName.Trim();
            entity.Login = model.Login.Trim();
            entity.RoleId = model.RoleId;
            entity.MailAccountId = model.MailAccountId;
            entity.IsActive = model.IsActive;

            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.Users.FirstOrDefault(x => x.Id == id);
            if (entity is null)
                throw new InvalidOperationException("User not found");

            _context.Users.Remove(entity);
            _context.SaveChanges();
        }
    }
}
