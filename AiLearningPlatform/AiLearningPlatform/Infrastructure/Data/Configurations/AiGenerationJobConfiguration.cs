
using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Configurations;

public sealed class AiGenerationJobConfiguration
    : IEntityTypeConfiguration<AiGenerationJob>
{
    public void Configure(
        EntityTypeBuilder<AiGenerationJob> builder)
    {
        builder.ToTable("AiGenerationJobs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.RequestedQuestionsCount)
            .IsRequired();

        builder.Property(x => x.GeneratedQuestionsCount)
            .HasDefaultValue(0);

        builder.Property(x => x.LlmCallsCount)
            .HasDefaultValue(0);

        builder.Property(x => x.ModelId)
            .HasMaxLength(200);

        builder.Property(x => x.RequestJson)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.PlanJson)
            .HasColumnType("jsonb");

        builder.Property(x => x.CheckpointJson)
            .HasColumnType("jsonb");

        builder.Property(x => x.ResultJson)
            .HasColumnType("jsonb");

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        // Швидке знаходження завдань для worker-а
        builder.HasIndex(x => new
        {
            x.Status,
            x.LeaseExpiresAtUtc
        });

        // Отримання історії генерацій викладача
        builder.HasIndex(x => new
        {
            x.CourseId,
            x.RequestedByUserId,
            x.CreatedAtUtc
        });
    }
}
