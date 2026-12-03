using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class RemarksStorage : IRemarksStorage
    {
        private readonly NormControlDbContext _context;

        public RemarksStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<RemarksViewModel> GetFullList()
        {
            return _context.Remarks
                .AsNoTracking()
                .Include(x => x.Comments)
                .ThenInclude(c => c.Template)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new RemarksViewModel
                {
                    Id = x.Id,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt,
                    Comments = x.Comments
                        .OrderBy(c => c.Id)
                        .Select(c => new CommentViewModel
                        {
                            Id = c.Id,
                            Text = c.Text,
                            PageNumber = c.PageNumber ?? 0,
                            RemarksId = c.RemarksId,
                            TemplateId = c.TemplateId,
                            TemplateTitle = c.Template != null ? c.Template.Title : null
                        })
                        .ToList()
                })
                .ToList();
        }

        public List<RemarksViewModel> GetFilteredList(RemarksSearchModel model)
        {
            var query = _context.Remarks
                .AsNoTracking()
                .Include(x => x.Comments)
                .ThenInclude(c => c.Template)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(model.Status))
            {
                var status = model.Status.Trim();
                query = query.Where(x => x.Status == status);
            }

            if (model.WorkVersionId.HasValue)
            {
                var wvId = model.WorkVersionId.Value;
                query = query.Where(r => _context.WorkVersions.Any(wv => wv.Id == wvId && wv.RemarksId == r.Id));
            }

            return query
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new RemarksViewModel
                {
                    Id = x.Id,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt,
                    Comments = x.Comments
                        .OrderBy(c => c.Id)
                        .Select(c => new CommentViewModel
                        {
                            Id = c.Id,
                            Text = c.Text,
                            PageNumber = c.PageNumber ?? 0,
                            RemarksId = c.RemarksId,
                            TemplateId = c.TemplateId,
                            TemplateTitle = c.Template != null ? c.Template.Title : null
                        })
                        .ToList()
                })
                .ToList();
        }

        public RemarksViewModel? GetElement(int id)
        {
            return _context.Remarks
                .AsNoTracking()
                .Include(x => x.Comments)
                .ThenInclude(c => c.Template)
                .Where(x => x.Id == id)
                .Select(x => new RemarksViewModel
                {
                    Id = x.Id,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt,
                    Comments = x.Comments
                        .OrderBy(c => c.Id)
                        .Select(c => new CommentViewModel
                        {
                            Id = c.Id,
                            Text = c.Text,
                            PageNumber = c.PageNumber ?? 0,
                            RemarksId = c.RemarksId,
                            TemplateId = c.TemplateId,
                            TemplateTitle = c.Template != null ? c.Template.Title : null
                        })
                        .ToList()
                })
                .FirstOrDefault();
        }

        public int Insert(RemarksBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Status))
                throw new ArgumentException("Status is required", nameof(model));

            var entity = new Models.Remarks
            {
                Status = model.Status.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.Remarks.Add(entity);
            _context.SaveChanges();

            return entity.Id;
        }

        public void Update(RemarksBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Status))
                throw new ArgumentException("Status is required", nameof(model));

            var entity = _context.Remarks.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("Remarks not found");

            entity.Status = model.Status.Trim();
            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.Remarks.FirstOrDefault(x => x.Id == id);
            if (entity is null)
                throw new InvalidOperationException("Remarks not found");

            _context.Remarks.Remove(entity);
            _context.SaveChanges();
        }

        public void DeleteRange(List<int> ids)
        {
            if (ids == null || ids.Count == 0)
                return;

            var uniqueIds = ids
                .Where(x => x > 0)
                .Distinct()
                .ToList();

            if (!uniqueIds.Any())
                return;

            var versions = _context.WorkVersions
                .Where(x => x.RemarksId.HasValue && uniqueIds.Contains(x.RemarksId.Value))
                .ToList();

            foreach (var version in versions)
            {
                version.RemarksId = null;
            }

            var remarks = _context.Remarks
                .Include(x => x.Comments)
                .Where(x => uniqueIds.Contains(x.Id))
                .ToList();

            if (remarks.Any())
            {
                _context.Remarks.RemoveRange(remarks);
            }

            _context.SaveChanges();
        }
    }
}
