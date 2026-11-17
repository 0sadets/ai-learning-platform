using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations;

public sealed class KnowledgeRelationEvidenceConfiguration
    : IEntityTypeConfiguration<KnowledgeRelationEvidence>
{
    public void Configure(
        EntityTypeBuilder<KnowledgeRelationEvidence> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Excerpt)
            .HasMaxLength(2500)
            .IsRequired();

        builder.HasOne(x => x.Relation)
            .WithMany(x => x.Evidences)
            .HasForeignKey(x => x.KnowledgeRelationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Material)
            .WithMany()
            .HasForeignKey(x => x.CourseMaterialId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.KnowledgeRelationId,
            x.CourseMaterialId,
            x.ChunkIndex,
            x.Role
        }).IsUnique();
    }
}

public sealed class CourseKnowledgeGraphConfiguration
    : IEntityTypeConfiguration<CourseKnowledgeGraph>
{
    public void Configure(
        EntityTypeBuilder<CourseKnowledgeGraph> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.CourseId)
            .IsUnique();

        builder.HasOne(x => x.Course)
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(x => x.SourceMaterialIdsJson)
            .HasColumnType("jsonb")
            .HasDefaultValue("[]");

        builder.Property(x => x.SourceContentHash)
            .HasMaxLength(64);

        builder.Property(x => x.Revision)
            .HasDefaultValue(0);

    }
}

public sealed class KnowledgeConceptConfiguration
    : IEntityTypeConfiguration<KnowledgeConcept>
{
    public void Configure(
        EntityTypeBuilder<KnowledgeConcept> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.NormalizedName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1500);

        builder.Property(x => x.IsManuallyEdited)
            .HasDefaultValue(false);

        builder.HasOne(x => x.Graph)
            .WithMany()
            .HasForeignKey(x => x.CourseKnowledgeGraphId)
            .OnDelete(DeleteBehavior.Cascade);


        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.LastSeenRevision)
            .HasDefaultValue(0);


        builder.HasIndex(x => new
        {
            x.CourseKnowledgeGraphId,
            x.NormalizedName
        }).IsUnique();
    }
}

public sealed class KnowledgeRelationConfiguration
    : IEntityTypeConfiguration<KnowledgeRelation>
{
    public void Configure(
        EntityTypeBuilder<KnowledgeRelation> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.SourceConcept)
            .WithMany()
            .HasForeignKey(x => x.SourceConceptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.TargetConcept)
            .WithMany()
            .HasForeignKey(x => x.TargetConceptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SourceMaterial)
            .WithMany()
            .HasForeignKey(x => x.SourceMaterialId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(x => x.IsManuallyEdited)
            .HasDefaultValue(false);

        builder.Property(x => x.EvidenceExcerpt)
            .HasMaxLength(2500);

        builder.HasIndex(x => new
        {
            x.SourceConceptId,
            x.TargetConceptId,
            x.Type
        }).IsUnique();
    }
}

public sealed class KnowledgeConceptEvidenceConfiguration
    : IEntityTypeConfiguration<KnowledgeConceptEvidence>
{
    public void Configure(
        EntityTypeBuilder<KnowledgeConceptEvidence> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Concept)
            .WithMany()
            .HasForeignKey(x => x.KnowledgeConceptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Material)
            .WithMany()
            .HasForeignKey(x => x.CourseMaterialId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Excerpt)
            .HasMaxLength(2500)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.KnowledgeConceptId,
            x.CourseMaterialId,
            x.ChunkIndex
        }).IsUnique();
    }
}




public class KnowledgeTopicConfiguration
    : IEntityTypeConfiguration<KnowledgeTopic>
{
    public void Configure(
        EntityTypeBuilder<KnowledgeTopic> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.IsManuallyEdited)
            .HasDefaultValue(false);

        builder.Property(x => x.NormalizedName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1500);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.LastSeenRevision)
            .HasDefaultValue(0);

        builder.HasOne(x => x.CourseKnowledgeGraph)
            .WithMany()
            .HasForeignKey(x => x.CourseKnowledgeGraphId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.CourseKnowledgeGraphId,
            x.NormalizedName
        }).IsUnique();
    }
}

public class KnowledgeTopicConceptConfiguration
    : IEntityTypeConfiguration<KnowledgeTopicConcept>
{
    public void Configure(
        EntityTypeBuilder<KnowledgeTopicConcept> builder)
    {
        builder.HasKey(x => new
        {
            x.KnowledgeTopicId,
            x.KnowledgeConceptId
        });

        builder.HasOne(x => x.Topic)
            .WithMany(x => x.ConceptLinks)
            .HasForeignKey(x => x.KnowledgeTopicId)
            .OnDelete(DeleteBehavior.Cascade);


        builder.HasOne(x => x.Concept)
            .WithMany()
            .HasForeignKey(x => x.KnowledgeConceptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.KnowledgeConceptId);
    }
}