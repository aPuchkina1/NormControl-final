using Microsoft.EntityFrameworkCore;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement
{
    public class NormControlDbContext : DbContext
    {
        public NormControlDbContext() { }

        public NormControlDbContext(DbContextOptions<NormControlDbContext> options) : base(options) { }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Work> Works => Set<Work>();
        public DbSet<WorkVersion> WorkVersions => Set<WorkVersion>();
        public DbSet<Remarks> Remarks => Set<Remarks>();
        public DbSet<Comment> Comments => Set<Comment>();

        public DbSet<TemplateCategory> TemplateCategories => Set<TemplateCategory>();
        public DbSet<Template> Templates => Set<Template>();

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();

        public DbSet<MailProvider> MailProviders => Set<MailProvider>();
        public DbSet<MailAccount> MailAccounts => Set<MailAccount>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(
                    "Server=localhost\\SQLEXPRESS;Database=NormControlDb;Trusted_Connection=True;TrustServerCertificate=True");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(NormControlDbContext).Assembly);

            Seed(modelBuilder);
        }

        private static void Seed(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Teacher" }
            );

            modelBuilder.Entity<MailProvider>().HasData(
                new MailProvider
                {
                    Id = 1,
                    Name = "Gmail",
                    ImapHost = "imap.gmail.com",
                    ImapPort = 993,
                    ImapSecurity = "SSL",
                    SmtpHost = "smtp.gmail.com",
                    SmtpPort = 587,
                    SmtpSecurity = "STARTTLS"
                },
                new MailProvider
                {
                    Id = 2,
                    Name = "Yandex",
                    ImapHost = "imap.yandex.ru",
                    ImapPort = 993,
                    ImapSecurity = "SSL",
                    SmtpHost = "smtp.yandex.ru",
                    SmtpPort = 465,
                    SmtpSecurity = "SSL"
                },
                new MailProvider
                {
                    Id = 3,
                    Name = "Mail.ru",
                    ImapHost = "imap.mail.ru",
                    ImapPort = 993,
                    ImapSecurity = "SSL",
                    SmtpHost = "smtp.mail.ru",
                    SmtpPort = 465,
                    SmtpSecurity = "SSL"
                },
                new MailProvider
                {
                    Id = 4,
                    Name = "ULSTU",
                    ImapHost = "email.ulstu.ru",
                    ImapPort = 993,
                    ImapSecurity = "SSL",
                    SmtpHost = "email.ulstu.ru",
                    SmtpPort = 587,
                    SmtpSecurity = "STARTTLS"
                }
            );
        }
    }
}