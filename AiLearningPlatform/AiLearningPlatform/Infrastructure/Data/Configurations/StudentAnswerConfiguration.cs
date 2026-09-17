using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public class StudentAnswerConfiguration
       : IEntityTypeConfiguration<StudentAnswer>
    {
        public void Configure(EntityTypeBuilder<StudentAnswer> builder)
        {
            builder.HasKey(a => a.Id);

            builder.HasOne(a => a.TestAttempt)
                .WithMany(t => t.Answers)
                .HasForeignKey(a => a.TestAttemptId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(a => a.Question)
                .WithMany(q => q.StudentAnswers)
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);


            builder.HasIndex(a => new
            {
                a.TestAttemptId,
                a.QuestionId
            })
            .IsUnique();
        }
    }
}
