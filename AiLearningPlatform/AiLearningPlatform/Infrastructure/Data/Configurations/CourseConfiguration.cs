using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public class CourseConfiguration : IEntityTypeConfiguration<Course>
    {
        public void Configure(EntityTypeBuilder<Course> builder)
        {
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(c => c.SeedKey)
                .HasMaxLength(100);

            builder.HasIndex(c => c.SeedKey)
                .IsUnique();

            builder.Property(c => c.Description)
                .HasMaxLength(2000);

            builder.Property(c => c.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.Property(c => c.IsArchived)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(c => c.Visibility)
                .IsRequired()
                .HasDefaultValue(CourseVisibility.Private);

            builder.HasOne(c => c.CreatedByUser)
                .WithMany(u => u.CreatedCourses)
                .HasForeignKey(c => c.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}