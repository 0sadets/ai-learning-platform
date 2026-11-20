namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record GenerateKnowledgeGraphDto(
    List<int> MaterialIds);

public sealed record KnowledgeGraphGenerationResultDto(
    int GraphId,
    int ConceptsCount,
    int RelationsCount,
    int EvidencesCount,
    int ProcessedChunksCount)
{
    public string GenerationMode { get; init; } = "Detailed";
};
