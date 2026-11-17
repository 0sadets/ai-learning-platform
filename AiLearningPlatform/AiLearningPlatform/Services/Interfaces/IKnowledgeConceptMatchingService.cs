using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeConceptMatchingService
{
    Task<IReadOnlyDictionary<string, int>> MatchAsync(
        IReadOnlyList<NewKnowledgeConceptMatchDto> newConcepts,
        IReadOnlyList<ExistingKnowledgeConceptMatchDto> existingConcepts,
        CancellationToken cancellationToken = default);
}
