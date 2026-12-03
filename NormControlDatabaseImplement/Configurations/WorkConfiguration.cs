using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class WorkConfiguration : IEntityTypeConfiguration<Work>
    {
        public void Configure(EntityTypeBuilder<Work> builder)
        {
            builder.ToTable("Works");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Subject).HasMaxLength(300).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(50).IsRequired();

            builder.HasIndex(x => x.StudentId).IsUnique();

            builder.HasMany(x => x.Versions)
                .WithOne(x => x.Work)
                .HasForeignKey(x => x.WorkId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
