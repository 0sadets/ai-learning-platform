using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
   public class EnrollmentConfiguration
    : IEntityTypeConfiguration<Enrollment>
    {
        public void Configure(EntityTypeBuilder<Enrollment> builder)
        {
            builder.HasKey(e => e.Id);

            builder.Property(e => e.EnrolledAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");



            builder.HasIndex(e => new
            {
                e.CourseId,
                e.UserId
            })
            .IsUnique();

            builder.Property(e => e.Source)
                .HasConversion<int>()
                .HasDefaultValue(EnrollmentSource.AddedByTeacher)
                .IsRequired();

            builder.HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(e => e.User)
                .WithMany(u => u.Enrollments)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
