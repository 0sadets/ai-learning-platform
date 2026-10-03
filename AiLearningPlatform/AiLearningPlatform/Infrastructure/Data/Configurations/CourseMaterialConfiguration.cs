using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public class CourseMaterialConfiguration
        : IEntityTypeConfiguration<CourseMaterial>
    {
        public void Configure(EntityTypeBuilder<CourseMaterial> builder)
        {
            builder.HasKey(m => m.Id);

            builder.Property(m => m.Title)
                .IsRequired()
                .HasMaxLength(300);

            builder.Property(m => m.Type)
                .IsRequired();

            builder.Property(m => m.TextContent)
                .HasColumnType("text");

            builder.Property(m => m.Url)
                .HasMaxLength(2000);

            // r2
            builder.Property(x => x.StorageKey)
               .HasMaxLength(1000);

            builder.Property(x => x.OriginalFileName)
                .HasMaxLength(255);

            builder.Property(x => x.ContentType)
                .HasMaxLength(255);

            builder.Property(x => x.FileSize);


            builder.Property(m => m.Order)
                .IsRequired();

            builder.Property(m => m.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

            builder.HasOne(m => m.Course)
                .WithMany(c => c.Materials)
                .HasForeignKey(m => m.CourseId)
                .OnDelete(DeleteBehavior.Cascade);


            builder.HasIndex(m => new
            {
                m.CourseId,
                m.Order
            });
        }
    }
}