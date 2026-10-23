
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.TestQuestions;

namespace AiLearningPlatform.Services.Implementations.Helpers;

public sealed record QuestionSourceData(
    int? MaterialId,
    string? Title,
    int? ChunkIndex,
    string? Excerpt
);

public static class QuestionSourceHelper
{
    public static QuestionSourceData Validate(
        CreateQuestionDto dto,
        IReadOnlyDictionary<int, CourseMaterial> sourceMaterials,
        int questionNumber)
    {
        if (dto.SourceMaterialId is <= 0)
        {
            throw new InvalidOperationException(
                $"Питання №{questionNumber}: некоректний ID джерела.");
        }

        var hasSnapshot =
            !string.IsNullOrWhiteSpace(dto.SourceMaterialTitle) ||
            dto.SourceChunkIndex.HasValue ||
            !string.IsNullOrWhiteSpace(dto.SourceExcerpt);

        // Звичайне питання без джерела
        if (!dto.SourceMaterialId.HasValue && !hasSnapshot)
        {
            if (dto.IsAiGenerated)
            {
                throw new InvalidOperationException(
                    $"Питання №{questionNumber}: " +
                    "для AI-згенерованого питання потрібне джерело.");
            }

            return new QuestionSourceData(
                null, null, null, null);
        }

        // Для джерела обов'язкові фрагмент і цитата
        if (dto.SourceChunkIndex is null or <= 0 ||
            string.IsNullOrWhiteSpace(dto.SourceExcerpt))
        {
            throw new InvalidOperationException(
                $"Питання №{questionNumber}: " +
                "джерело повинно містити номер фрагмента та цитату.");
        }

        var excerpt = dto.SourceExcerpt.Trim();

        if (excerpt.Length < 15 || excerpt.Length > 1000)
        {
            throw new InvalidOperationException(
                $"Питання №{questionNumber}: " +
                "цитата повинна містити від 15 до 1000 символів.");
        }

        // Актуальний матеріал курсу
        if (dto.SourceMaterialId is int materialId)
        {
            if (!sourceMaterials.TryGetValue(
                    materialId,
                    out var material))
            {
                throw new InvalidOperationException(
                    $"Питання №{questionNumber}: " +
                    "джерело не знайдено в цьому курсі.");
            }

            var title = material.Title.Trim();

            if (title.Length == 0 || title.Length > 300)
            {
                throw new InvalidOperationException(
                    "Некоректна назва навчального матеріалу.");
            }

            return new QuestionSourceData(
                material.Id,
                title,
                dto.SourceChunkIndex,
                excerpt);
        }

        // Історичне джерело, матеріал якого видалено
        var snapshotTitle = dto.SourceMaterialTitle?.Trim();

        if (string.IsNullOrWhiteSpace(snapshotTitle) ||
            snapshotTitle.Length > 300)
        {
            throw new InvalidOperationException(
                $"Питання №{questionNumber}: " +
                "необхідно вказати назву історичного джерела.");
        }

        return new QuestionSourceData(
            null,
            snapshotTitle,
            dto.SourceChunkIndex,
            excerpt);
    }
}
