using Microsoft.EntityFrameworkCore;
using NormControlContracts.BindingModels;
using NormControlContracts.SearchModels;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class MailAccountStorage : IMailAccountStorage
    {
        private readonly NormControlDbContext _context;

        public MailAccountStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<MailAccountViewModel> GetFullList()
        {
            return _context.MailAccounts
                .AsNoTracking()
                .Include(x => x.Provider)
                .OrderBy(x => x.EmailAddress)
                .Select(x => new MailAccountViewModel
                {
                    Id = x.Id,
                    EmailAddress = x.EmailAddress,
                    IsEnabled = x.IsEnabled,
                    MailProviderId = x.MailProviderId,
                    MailProviderName = x.Provider != null ? x.Provider.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .ToList();
        }

        public List<MailAccountViewModel> GetFilteredList(MailAccountSearchModel model)
        {
            var query = _context.MailAccounts
                .AsNoTracking()
                .Include(x => x.Provider)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(model.EmailAddress))
            {
                var email = model.EmailAddress.Trim();
                query = query.Where(x => x.EmailAddress.Contains(email));
            }

            if (model.MailProviderId.HasValue)
                query = query.Where(x => x.MailProviderId == model.MailProviderId.Value);

            if (model.IsEnabled.HasValue)
                query = query.Where(x => x.IsEnabled == model.IsEnabled.Value);

            if (model.UserId.HasValue)
            {
                var userId = model.UserId.Value;
                query = query.Where(x => _context.Users.Any(u => u.Id == userId && u.MailAccountId == x.Id));
            }

            return query
                .OrderBy(x => x.EmailAddress)
                .Select(x => new MailAccountViewModel
                {
                    Id = x.Id,
                    EmailAddress = x.EmailAddress,
                    IsEnabled = x.IsEnabled,
                    MailProviderId = x.MailProviderId,
                    MailProviderName = x.Provider != null ? x.Provider.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .ToList();
        }

        public MailAccountViewModel? GetElement(int id)
        {
            return _context.MailAccounts
                .AsNoTracking()
                .Include(x => x.Provider)
                .Where(x => x.Id == id)
                .Select(x => new MailAccountViewModel
                {
                    Id = x.Id,
                    EmailAddress = x.EmailAddress,
                    IsEnabled = x.IsEnabled,
                    MailProviderId = x.MailProviderId,
                    MailProviderName = x.Provider != null ? x.Provider.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .FirstOrDefault();
        }

        public MailAccountFullViewModel? GetFullElement(int id)
        {
            return _context.MailAccounts
                .AsNoTracking()
                .Include(x => x.Provider)
                .Where(x => x.Id == id)
                .Select(x => new MailAccountFullViewModel
                {
                    Id = x.Id,
                    EmailAddress = x.EmailAddress,
                    AppPasswordEnc = x.AppPasswordEnc,
                    IsEnabled = x.IsEnabled,
                    MailProviderId = x.MailProviderId,
                    MailProviderName = x.Provider != null ? x.Provider.Name : string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                })
                .FirstOrDefault();
        }

        public int Insert(MailAccountBindingModel model)
        {
            if (string.IsNullOrWhiteSpace(model.EmailAddress))
                throw new ArgumentException("EmailAddress is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.AppPasswordEnc))
                throw new ArgumentException("AppPasswordEnc is required", nameof(model));

            var now = DateTime.Now;

            var entity = new Models.MailAccount
            {
                EmailAddress = model.EmailAddress.Trim(),
                AppPasswordEnc = model.AppPasswordEnc,
                IsEnabled = model.IsEnabled,
                MailProviderId = model.MailProviderId,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.MailAccounts.Add(entity);
            _context.SaveChanges();

            return entity.Id;
        }

        public void Update(MailAccountBindingModel model)
        {
            if (model.Id is null)
                throw new ArgumentException("Id is required", nameof(model));

            if (string.IsNullOrWhiteSpace(model.EmailAddress))
                throw new ArgumentException("EmailAddress is required", nameof(model));

            var entity = _context.MailAccounts.FirstOrDefault(x => x.Id == model.Id.Value);
            if (entity is null)
                throw new InvalidOperationException("MailAccount not found");

            entity.EmailAddress = model.EmailAddress.Trim();
            entity.IsEnabled = model.IsEnabled;
            entity.MailProviderId = model.MailProviderId;

            if (!string.IsNullOrWhiteSpace(model.AppPasswordEnc))
                entity.AppPasswordEnc = model.AppPasswordEnc;

            entity.UpdatedAt = DateTime.Now;

            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var entity = _context.MailAccounts.FirstOrDefault(x => x.Id == id);
            if (entity is null)
                throw new InvalidOperationException("MailAccount not found");

            _context.MailAccounts.Remove(entity);
            _context.SaveChanges();
        }
    }
}
