using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public class StudentAnswerOptionConfiguration
      : IEntityTypeConfiguration<StudentAnswerOption>
    {
        public void Configure(EntityTypeBuilder<StudentAnswerOption> builder)
        {
            builder.HasKey(x => new
            {
                x.StudentAnswerId,
                x.AnswerOptionId
            });

            builder.HasOne(x => x.StudentAnswer)
                .WithMany(a => a.SelectedOptions)
                .HasForeignKey(x => x.StudentAnswerId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(x => x.AnswerOption)
                .WithMany()
                .HasForeignKey(x => x.AnswerOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
