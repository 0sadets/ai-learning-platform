
namespace AiLearningPlatform.Models.DTOs.Ai;

public sealed class AiGeneratedQuestionSetDto
{
    public List<AiGeneratedQuestionDto> Questions { get; set; }
        = new();
}

public sealed class AiGeneratedQuestionDto
{
    public string Text { get; set; } = string.Empty;

    public int Type { get; set; }

    public int Points { get; set; }

    public List<AiGeneratedAnswerOptionDto> Options { get; set; }
        = new();
}

public sealed class AiGeneratedAnswerOptionDto
{
    public string Text { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}

public sealed record AiChunkQuestionsPreviewDto(
    int MaterialId,
    int ChunkIndex,
    int ChunkCount,
    string ModelId,
    long DurationMs,
    List<AiGeneratedQuestionDto> Questions
);
