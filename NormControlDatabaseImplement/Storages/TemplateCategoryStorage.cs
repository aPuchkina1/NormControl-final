using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class TemplateCategoryStorage : ITemplateCategoryStorage
    {
        private readonly NormControlDbContext _context;

        public TemplateCategoryStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<TemplateCategoryViewModel> GetFullList()
        {
            return _context.TemplateCategories
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new TemplateCategoryViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToList();
        }

        public List<TemplateCategoryViewModel> GetFilteredList(TemplateCategorySearchModel model)
        {
            var query = _context.TemplateCategories.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(model.Name))
            {
                var name = model.Name.Trim();
                query = query.Where(x => x.Name.Contains(name));
            }

            return query
                .OrderBy(x => x.Name)
                .Select(x => new TemplateCategoryViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .ToList();
        }

        public TemplateCategoryViewModel? GetElement(int id)
        {
            return _context.TemplateCategories
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new TemplateCategoryViewModel
                {
                    Id = x.Id,
                    Name = x.Name
                })
                .FirstOrDefault();
        }

        public void Insert(TemplateCategoryBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
                throw new ArgumentException("Name is required", nameof(model));

            var entity = new Models.TemplateCategory
            {
                Name = model.Name.Trim()
            };

            _context.TemplateCategories.Add(entity);
            _context.SaveChanges();
        }

        public void Update(TemplateCategoryBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Name))
                throw new ArgumentException("Name is required", nameof(model));

            var entity = _context.TemplateCategories.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("TemplateCategory not found");

            entity.Name = model.Name.Trim();

            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.TemplateCategories.FirstOrDefault(x => x.Id == id);
            if (entity is null)
                throw new InvalidOperationException("TemplateCategory not found");

            _context.TemplateCategories.Remove(entity);
            _context.SaveChanges();
        }
    }
}
