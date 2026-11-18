using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations;

public sealed class QuestionKnowledgeConceptConfiguration
    : IEntityTypeConfiguration<QuestionKnowledgeConcept>
{
    public void Configure(
        EntityTypeBuilder<QuestionKnowledgeConcept> builder)
    {
        builder.HasKey(x => new
        {
            x.QuestionId,
            x.KnowledgeConceptId
        });

        builder.Property(x => x.Source)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.IsConfirmed)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.Question)
            .WithMany(x => x.KnowledgeConceptLinks)
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.KnowledgeConcept)
            .WithMany(x => x.QuestionLinks)
            .HasForeignKey(x => x.KnowledgeConceptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.KnowledgeConceptId);
    }
}