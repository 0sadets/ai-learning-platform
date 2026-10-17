using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public class QuestionConfiguration : IEntityTypeConfiguration<Question>
    {
        public void Configure(EntityTypeBuilder<Question> builder)
        {
            builder.HasKey(q => q.Id);

            builder.Property(q => q.Text)
                .IsRequired();

            builder.Property(q => q.Order)
                .IsRequired();
            builder.Property(q => q.Type)
                .IsRequired();

            builder.Property(x => x.Points)
                .HasDefaultValue(1);

            builder.HasOne(q => q.Test)
                .WithMany(t => t.Questions)
                .HasForeignKey(q => q.TestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(q => new { q.TestId, q.Order });
        }
    }
}
