using Microsoft.EntityFrameworkCore;
using NormControlContracts.StoragesContracts;
using NormControlContracts.ViewModels;

namespace NormControlDatabaseImplement.Storages
{
    public class MailProviderStorage : IMailProviderStorage
    {
        private readonly NormControlDbContext _context;

        public MailProviderStorage(NormControlDbContext context)
        {
            _context = context;
        }

        public List<MailProviderViewModel> GetFullList()
        {
            return _context.MailProviders
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new MailProviderViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    ImapHost = x.ImapHost,
                    ImapPort = x.ImapPort,
                    ImapSecurity = x.ImapSecurity,
                    SmtpHost = x.SmtpHost,
                    SmtpPort = x.SmtpPort,
                    SmtpSecurity = x.SmtpSecurity
                })
                .ToList();
        }

        public MailProviderViewModel? GetElement(int id)
        {
            return _context.MailProviders
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new MailProviderViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    ImapHost = x.ImapHost,
                    ImapPort = x.ImapPort,
                    ImapSecurity = x.ImapSecurity,
                    SmtpHost = x.SmtpHost,
                    SmtpPort = x.SmtpPort,
                    SmtpSecurity = x.SmtpSecurity
                })
                .FirstOrDefault();
        }
    }
}
