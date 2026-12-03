using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class CommentStorage : ICommentStorage
    {
        private readonly NormControlDbContext _context;

        public CommentStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<CommentViewModel> GetFullList()
        {
            return _context.Comments
                .AsNoTracking()
                .Include(x => x.Template)
                .OrderByDescending(x => x.Id)
                .Select(x => new CommentViewModel
                {
                    Id = x.Id,
                    Text = x.Text,
                    PageNumber = x.PageNumber ?? 0,
                    RemarksId = x.RemarksId,
                    TemplateId = x.TemplateId,
                    TemplateTitle = x.Template != null ? x.Template.Title : null
                })
                .ToList();
        }

        public List<CommentViewModel> GetFilteredList(CommentSearchModel model)
        {
            var query = _context.Comments
                .AsNoTracking()
                .Include(x => x.Template)
                .AsQueryable();

            if (model.RemarksId.HasValue)
                query = query.Where(x => x.RemarksId == model.RemarksId.Value);

            if (model.TemplateId.HasValue)
                query = query.Where(x => x.TemplateId == model.TemplateId.Value);

            if (model.WorkVersionId.HasValue)
            {
                var wvId = model.WorkVersionId.Value;
                query = query.Where(c => _context.WorkVersions.Any(wv => wv.Id == wvId && wv.RemarksId == c.RemarksId));
            }

            return query
                .OrderByDescending(x => x.Id)
                .Select(x => new CommentViewModel
                {
                    Id = x.Id,
                    Text = x.Text,
                    PageNumber = x.PageNumber ?? 0,
                    RemarksId = x.RemarksId,
                    TemplateId = x.TemplateId,
                    TemplateTitle = x.Template != null ? x.Template.Title : null
                })
                .ToList();
        }

        public CommentViewModel? GetElement(int id)
        {
            return _context.Comments
                .AsNoTracking()
                .Include(x => x.Template)
                .Where(x => x.Id == id)
                .Select(x => new CommentViewModel
                {
                    Id = x.Id,
                    Text = x.Text,
                    PageNumber = x.PageNumber ?? 0,
                    RemarksId = x.RemarksId,
                    TemplateId = x.TemplateId,
                    TemplateTitle = x.Template != null ? x.Template.Title : null
                })
                .FirstOrDefault();
        }

        public void Insert(CommentBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Text))
                throw new ArgumentException("Text is required", nameof(model));

            var entity = new Models.Comment
            {
                Text = model.Text,
                PageNumber = model.PageNumber,
                RemarksId = model.RemarksId,
                TemplateId = model.TemplateId
            };

            _context.Comments.Add(entity);
            _context.SaveChanges();
        }

        public void Update(CommentBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.Text))
                throw new ArgumentException("Text is required", nameof(model));

            var entity = _context.Comments.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("Comment not found");

            entity.Text = model.Text;
            entity.PageNumber = model.PageNumber;
            entity.RemarksId = model.RemarksId;
            entity.TemplateId = model.TemplateId;

            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.Comments.FirstOrDefault(x => x.Id == id);
            if (entity is null)
                throw new InvalidOperationException("Comment not found");

            _context.Comments.Remove(entity);
            _context.SaveChanges();
        }
    }
}
