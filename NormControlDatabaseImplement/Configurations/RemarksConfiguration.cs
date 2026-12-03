using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class RemarksConfiguration : IEntityTypeConfiguration<Remarks>
    {
        public void Configure(EntityTypeBuilder<Remarks> builder)
        {
            builder.ToTable("Remarks");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Status).HasMaxLength(50).IsRequired();

            builder.HasMany(x => x.Comments)
                .WithOne(x => x.Remarks)
                .HasForeignKey(x => x.RemarksId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
