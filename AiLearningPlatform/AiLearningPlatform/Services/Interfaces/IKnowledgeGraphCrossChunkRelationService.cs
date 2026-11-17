using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphCrossChunkRelationService
{

    Task<IReadOnlyList<CrossChunkRelationProposalDto>> SuggestAsync(
        IReadOnlyCollection<CrossChunkConceptDto> concepts,
        IReadOnlyCollection<CrossChunkExistingRelationDto> existingRelations,
        string modelKey,
        CancellationToken cancellationToken = default,
        bool allowSameChunk = false);
}
