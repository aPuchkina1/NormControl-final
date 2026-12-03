using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class TemplateCategoryConfiguration : IEntityTypeConfiguration<TemplateCategory>
    {
        public void Configure(EntityTypeBuilder<TemplateCategory> builder)
        {
            builder.ToTable("TemplateCategories");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();

            builder.HasIndex(x => x.Name).IsUnique();

            builder.HasMany(x => x.Templates)
                .WithOne(x => x.TemplateCategory)
                .HasForeignKey(x => x.TemplateCategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
