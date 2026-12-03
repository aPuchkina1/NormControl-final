using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class TemplateStorage : ITemplateStorage
    {
        private readonly NormControlDbContext _context;

        public TemplateStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<TemplateViewModel> GetFullList()
        {
            return _context.Templates
                .AsNoTracking()
                .Include(x => x.TemplateCategory)
                .OrderByDescending(x => x.UpdatedAt)
                .Select(x => new TemplateViewModel
                {
                    Id = x.Id,
                    Title = x.Title,
                    Body = x.Body,
                    IsActive = x.IsActive,
                    TemplateCategoryId = x.TemplateCategoryId,
                    TemplateCategoryName = x.TemplateCategory != null ? x.TemplateCategory.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .ToList();
        }

        public List<TemplateViewModel> GetFilteredList(TemplateSearchModel model)
        {
            var query = _context.Templates
                .AsNoTracking()
                .Include(x => x.TemplateCategory)
                .AsQueryable();

            if (model.TemplateCategoryId.HasValue)
                query = query.Where(x => x.TemplateCategoryId == model.TemplateCategoryId.Value);

            if (!string.IsNullOrWhiteSpace(model.Title))
            {
                var title = model.Title.Trim();
                query = query.Where(x => x.Title.Contains(title));
            }

            if (model.IsActive.HasValue)
                query = query.Where(x => x.IsActive == model.IsActive.Value);

            return query
                .OrderByDescending(x => x.UpdatedAt)
                .Select(x => new TemplateViewModel
                {
                    Id = x.Id,
                    Title = x.Title,
                    Body = x.Body,
                    IsActive = x.IsActive,
                    TemplateCategoryId = x.TemplateCategoryId,
                    TemplateCategoryName = x.TemplateCategory != null ? x.TemplateCategory.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .ToList();
        }

        public TemplateViewModel? GetElement(int id)
        {
            return _context.Templates
                .AsNoTracking()
                .Include(x => x.TemplateCategory)
                .Where(x => x.Id == id)
                .Select(x => new TemplateViewModel
                {
                    Id = x.Id,
                    Title = x.Title,
                    Body = x.Body,
                    IsActive = x.IsActive,
                    TemplateCategoryId = x.TemplateCategoryId,
                    TemplateCategoryName = x.TemplateCategory != null ? x.TemplateCategory.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .FirstOrDefault();
        }

        public void Insert(TemplateBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Title))
                throw new ArgumentException("Title is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Body))
                throw new ArgumentException("Body is required", nameof(model));

            var now = DateTime.Now;

            var entity = new Models.Template
            {
                Title = model.Title.Trim(),
                Body = model.Body,
                IsActive = model.IsActive,
                TemplateCategoryId = model.TemplateCategoryId,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.Templates.Add(entity);
            _context.SaveChanges();
        }

        public void Update(TemplateBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Title))
                throw new ArgumentException("Title is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Body))
                throw new ArgumentException("Body is required", nameof(model));

            var entity = _context.Templates.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("Template not found");

            entity.Title = model.Title.Trim();
            entity.Body = model.Body;
            entity.IsActive = model.IsActive;
            entity.TemplateCategoryId = model.TemplateCategoryId;
            entity.UpdatedAt = DateTime.Now;

            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.Templates.FirstOrDefault(x => x.Id == id);
            if (entity is null)
                throw new InvalidOperationException("Template not found");

            _context.Templates.Remove(entity);
            _context.SaveChanges();
        }
    }
}
