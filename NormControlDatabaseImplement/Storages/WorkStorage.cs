using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class WorkStorage : IWorkStorage
    {
        private readonly NormControlDbContext _context;

        public WorkStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<WorkViewModel> GetFullList()
        {
            return _context.Works
                .AsNoTracking()
                .Include(x => x.Student)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new WorkViewModel
                {
                    Id = x.Id,
                    StudentId = x.StudentId,
                    StudentFullName = x.Student != null ? x.Student.FullName : string.Empty,
                    Subject = x.Subject,
                    Year = x.Year,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt
                })
                .ToList();
        }

        public List<WorkViewModel> GetFilteredList(WorkSearchModel model)
        {
            var query = _context.Works
                .AsNoTracking()
                .Include(x => x.Student)
                .AsQueryable();

            if (model.StudentId.HasValue)
                query = query.Where(x => x.StudentId == model.StudentId.Value);

            if (!string.IsNullOrWhiteSpace(model.Subject))
            {
                var subject = model.Subject.Trim();
                query = query.Where(x => x.Subject.Contains(subject));
            }

            if (model.Year.HasValue)
                query = query.Where(x => x.Year == model.Year.Value);

            if (!string.IsNullOrWhiteSpace(model.Status))
            {
                var status = model.Status.Trim();
                query = query.Where(x => x.Status == status);
            }

            return query
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new WorkViewModel
                {
                    Id = x.Id,
                    StudentId = x.StudentId,
                    StudentFullName = x.Student != null ? x.Student.FullName : string.Empty,
                    Subject = x.Subject,
                    Year = x.Year,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt
                })
                .ToList();
        }

        public WorkViewModel? GetElement(int id)
        {
            return _context.Works
                .AsNoTracking()
                .Include(x => x.Student)
                .Where(x => x.Id == id)
                .Select(x => new WorkViewModel
                {
                    Id = x.Id,
                    StudentId = x.StudentId,
                    StudentFullName = x.Student != null ? x.Student.FullName : string.Empty,
                    Subject = x.Subject,
                    Year = x.Year,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt
                })
                .FirstOrDefault();
        }

        public WorkViewModel? GetElementByStudentId(int studentId)
        {
            return _context.Works
                .AsNoTracking()
                .Include(x => x.Student)
                .Where(x => x.StudentId == studentId)
                .Select(x => new WorkViewModel
                {
                    Id = x.Id,
                    StudentId = x.StudentId,
                    StudentFullName = x.Student != null ? x.Student.FullName : string.Empty,
                    Subject = x.Subject,
                    Year = x.Year,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt
                })
                .FirstOrDefault();
        }

        public int Insert(WorkBindingModel model)
        {
            if (model.StudentId <= 0)
                throw new ArgumentException("StudentId is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Subject))
                throw new ArgumentException("Subject is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Status))
                throw new ArgumentException("Status is required", nameof(model));

            var entity = new Models.Work
            {
                StudentId = model.StudentId,
                Subject = model.Subject.Trim(),
                Year = model.Year,
                Status = model.Status.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.Works.Add(entity);
            _context.SaveChanges();

            return entity.Id;
        }

        public void Update(WorkBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (model.StudentId <= 0)
                throw new ArgumentException("StudentId is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Subject))
                throw new ArgumentException("Subject is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Status))
                throw new ArgumentException("Status is required", nameof(model));

            var entity = _context.Works.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("Work not found");

            entity.StudentId = model.StudentId;
            entity.Subject = model.Subject.Trim();
            entity.Year = model.Year;
            entity.Status = model.Status.Trim();

            _context.SaveChanges();
        }
    }
}
