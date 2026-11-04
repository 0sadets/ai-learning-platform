
using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations;

public sealed class CourseMaterialContentSnapshotConfiguration
    : IEntityTypeConfiguration<CourseMaterialContentSnapshot>
{
    public void Configure(
        EntityTypeBuilder<CourseMaterialContentSnapshot> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.SourceUrl)
            .HasMaxLength(2048)
            .IsRequired();

        builder.Property(x => x.StorageKey)
            .HasMaxLength(1024)
            .IsRequired();

        builder.Property(x => x.ContentSha256)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.CharacterCount)
            .IsRequired();

        builder.Property(x => x.FetchedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.CourseMaterial)
            .WithMany()
            .HasForeignKey(x => x.CourseMaterialId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new
        {
            x.CourseMaterialId,
            x.FetchedAtUtc
        });
    }
}
