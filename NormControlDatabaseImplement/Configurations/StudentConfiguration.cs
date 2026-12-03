using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NormControlDatabaseImplement.Models;

namespace NormControlDatabaseImplement.Configurations
{
    public class StudentConfiguration : IEntityTypeConfiguration<Student>
    {
        public void Configure(EntityTypeBuilder<Student> builder)
        {
            builder.ToTable("Students");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            builder.Property(x => x.GroupName).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(200).IsRequired();

            builder.HasIndex(x => new { x.Email, x.GroupName }).IsUnique();

            builder.HasOne(x => x.Work)
                .WithOne(x => x.Student)
                .HasForeignKey<Work>(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
