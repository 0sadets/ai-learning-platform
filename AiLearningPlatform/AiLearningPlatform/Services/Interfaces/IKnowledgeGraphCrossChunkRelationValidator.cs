using AiLearningPlatform.Models.DTOs.KnowledgeGraph;

namespace AiLearningPlatform.Services.Interfaces;

public interface IKnowledgeGraphCrossChunkRelationValidator
{
    Task<IReadOnlyList<CrossChunkRelationProposalDto>> ValidateAsync(
        IReadOnlyCollection<CrossChunkRelationProposalDto> proposals,
        IReadOnlyCollection<CrossChunkConceptDto> concepts,
        IReadOnlyCollection<CrossChunkSourceDto> chunks,
        string modelKey,
        CancellationToken cancellationToken = default);
}
