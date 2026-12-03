using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class WorkVersionConfiguration : IEntityTypeConfiguration<WorkVersion>
    {
        public void Configure(EntityTypeBuilder<WorkVersion> builder)
        {
            builder.ToTable("WorkVersions");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.PdfPath).HasMaxLength(500).IsRequired();

            builder.HasIndex(x => new { x.WorkId, x.VersionNo }).IsUnique();

            builder.Property(x => x.FileHash).HasMaxLength(128);

            builder.HasOne(x => x.CheckedByUser)
                .WithMany(u => u.CheckedVersions)
                .HasForeignKey(x => x.CheckedByUserId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(x => x.Remarks)
                .WithOne(r => r.WorkVersion)
                .HasForeignKey<WorkVersion>(x => x.RemarksId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
