using AiLearningPlatform.Models.Domain.Entities;
using AngleSharp.Dom;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public sealed class TestAttemptConceptAssessmentConfiguration : IEntityTypeConfiguration<TestAttemptConceptAssessment>
    {
        public void Configure(EntityTypeBuilder<TestAttemptConceptAssessment> builder)
        {
            builder.HasKey(x => x.Id);

            builder.HasIndex(x => new
            {
                x.TestAttemptId,
                x.QuestionId,
                x.KnowledgeConceptId
            }).IsUnique();

            builder.HasIndex(x => new
            {
                x.KnowledgeConceptId,
                x.TestAttemptId
            });

            builder.HasOne<TestAttempt>()
                .WithMany()
                .HasForeignKey(x => x.TestAttemptId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
