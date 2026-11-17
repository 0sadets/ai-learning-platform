namespace AiLearningPlatform.Models.DTOs.KnowledgeGraph;

public sealed record KnowledgeRelationEnrichmentResultDto(
    int GraphId,
    int CourseId,
    int GraphRevision,
    int RelationsBefore,
    int RelationsAdded,
    int RelationsAfter,
    int IsolatedConceptsBefore,
    int IsolatedConceptsAfter
);
