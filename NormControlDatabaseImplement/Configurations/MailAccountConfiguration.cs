using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class MailAccountConfiguration : IEntityTypeConfiguration<MailAccount>
    {
        public void Configure(EntityTypeBuilder<MailAccount> builder)
        {
            builder.ToTable("MailAccounts");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.EmailAddress).HasMaxLength(200).IsRequired();
            builder.Property(x => x.AppPasswordEnc).HasMaxLength(500).IsRequired();

            builder.HasIndex(x => x.EmailAddress).IsUnique();

            builder.HasOne(x => x.Provider)
                .WithMany(x => x.Accounts)
                .HasForeignKey(x => x.MailProviderId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
