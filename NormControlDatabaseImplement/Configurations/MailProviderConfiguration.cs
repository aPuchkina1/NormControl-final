using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class MailProviderConfiguration : IEntityTypeConfiguration<MailProvider>
    {
        public void Configure(EntityTypeBuilder<MailProvider> builder)
        {
            builder.ToTable("MailProviders");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
            builder.Property(x => x.ImapHost).HasMaxLength(200).IsRequired();
            builder.Property(x => x.ImapSecurity).HasMaxLength(30).IsRequired();
            builder.Property(x => x.SmtpHost).HasMaxLength(200).IsRequired();
            builder.Property(x => x.SmtpSecurity).HasMaxLength(30).IsRequired();

            builder.HasIndex(x => x.Name).IsUnique();

            builder.HasMany(x => x.Accounts)
                .WithOne(x => x.Provider)
                .HasForeignKey(x => x.MailProviderId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
