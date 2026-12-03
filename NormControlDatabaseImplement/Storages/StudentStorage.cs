using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class StudentStorage : IStudentStorage
    {
        private readonly NormControlDbContext _context;

        public StudentStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<StudentViewModel> GetFullList()
        {
            return _context.Students
                .AsNoTracking()
                .OrderBy(x => x.FullName)
                .Select(x => new StudentViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    GroupName = x.GroupName,
                    Email = x.Email
                })
                .ToList();
        }

        public List<StudentViewModel> GetFilteredList(StudentSearchModel model)
        {
            var query = _context.Students.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(model.FullName))
            {
                var name = model.FullName.Trim();
                query = query.Where(x => x.FullName.Contains(name));
            }

            if (!string.IsNullOrWhiteSpace(model.GroupName))
            {
                var group = model.GroupName.Trim();
                query = query.Where(x => x.GroupName.Contains(group));
            }

            return query
                .OrderBy(x => x.FullName)
                .Select(x => new StudentViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    GroupName = x.GroupName,
                    Email = x.Email
                })
                .ToList();
        }

        public StudentViewModel? GetElement(int id)
        {
            return _context.Students
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new StudentViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    GroupName = x.GroupName,
                    Email = x.Email
                })
                .FirstOrDefault();
        }

        public StudentViewModel? GetElementByEmailAndGroup(string email, string groupName)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(groupName))
                return null;

            var normalizedEmail = email.Trim().ToUpper();
            var normalizedGroup = NormalizeGroup(groupName);

            return _context.Students
                .AsNoTracking()
                .Where(x =>
                    x.Email.Trim().ToUpper() == normalizedEmail &&
                    x.GroupName.Trim().ToUpper().Replace(" ", "").Replace("-", "") == normalizedGroup)
                .Select(x => new StudentViewModel
                {
                    Id = x.Id,
                    FullName = x.FullName,
                    GroupName = x.GroupName,
                    Email = x.Email
                })
                .FirstOrDefault();
        }

        public int Insert(StudentBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("FullName is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.GroupName))
                throw new ArgumentException("GroupName is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Email))
                throw new ArgumentException("Email is required", nameof(model));

            var entity = new Models.Student
            {
                FullName = model.FullName.Trim(),
                GroupName = model.GroupName.Trim(),
                Email = model.Email.Trim()
            };

            _context.Students.Add(entity);
            _context.SaveChanges();

            return entity.Id;
        }

        public void Update(StudentBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.FullName))
                throw new ArgumentException("FullName is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.GroupName))
                throw new ArgumentException("GroupName is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Email))
                throw new ArgumentException("Email is required", nameof(model));

            var entity = _context.Students.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("Student not found");

            entity.FullName = model.FullName.Trim();
            entity.GroupName = model.GroupName.Trim();
            entity.Email = model.Email.Trim();

            _context.SaveChanges();
        }

        private static string NormalizeGroup(string groupName)
        {
            return groupName
                .Trim()
                .ToUpper()
                .Replace(" ", "")
                .Replace("-", "");
        }
    }
}
