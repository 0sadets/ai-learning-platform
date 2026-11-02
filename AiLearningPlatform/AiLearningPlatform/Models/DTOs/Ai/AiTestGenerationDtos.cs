
namespace AiLearningPlatform.Models.DTOs.Ai;

public sealed class AiTestGenerationRequestDto
{
    public List<int> MaterialIds { get; set; } = new();
  

    public string Difficulty { get; set; } = "medium";

    public AiQuestionCountsDto? QuestionCounts { get; set; }

    // Обчислюємо загальну кількість на сервері,
    // а не отримуємо її від клієнта.
    [System.Text.Json.Serialization.JsonIgnore]
    public int QuestionsCount =>
        QuestionCounts is null
            ? 0
            : QuestionCounts.SingleChoice
            + QuestionCounts.MultipleChoice
            + QuestionCounts.TrueFalse;
    public Dictionary<int, PdfPageRangeDto> PdfPageRanges
    { get; set; } = new();
    public List<string>? ExistingQuestions { get; init; } = new();


}

public sealed class AiGeneratedTestQuestionDto
{
    public string Text { get; set; } = string.Empty;

    public int Type { get; set; } = 1;

    public int Points { get; set; } = 1;

    public List<AiGeneratedAnswerOptionDto> Options { get; set; }
        = new();

    public int SourceMaterialId { get; set; }

    public string SourceMaterialTitle { get; set; }
        = string.Empty;

    public int SourceChunkIndex { get; set; }

    public string SourceExcerpt { get; set; }
        = string.Empty;
}

public sealed record AiGenerationCallStatsDto(
    string ModelId,
    int QuestionsCount,
    long DurationMs,
    int? PromptTokens,
    int? CompletionTokens
);


public sealed record AiTestGenerationResultDto(
    string ModelId,
    int RequestedQuestionsCount,
    int SourceChunksCount,
    long DurationMs,
    IReadOnlyList<AiGenerationCallStatsDto> Calls,
    IReadOnlyList<AiGeneratedTestQuestionDto> Questions
)
{
    public int SelectedSourceChunksCount { get; init; }

    public bool IsPartialCoverage { get; init; }


    public int GeneratedQuestionsCount { get; init; }

    public bool IsPartialResult { get; init; }

    public int DetectedTopicsCount { get; init; }

    public int CoveredTopicsCount { get; init; }

    public AiQuestionCountsDto RequestedQuestionCounts
    { get; init; } = new();

    public AiQuestionCountsDto GeneratedQuestionCounts
    { get; init; } = new();

    public IReadOnlyList<string> Warnings { get; init; }
        = Array.Empty<string>();

}

public sealed class AiQuestionCountsDto
{
    public int SingleChoice { get; set; }

    public int MultipleChoice { get; set; }

    public int TrueFalse { get; set; }
}


public sealed class AiLlmQuestionsResponse
{
    public List<AiLlmQuestionDto> Questions { get; set; } = new();
}

public sealed class AiLlmQuestionDto
{
    public string Text { get; set; } = string.Empty;

    public int Type { get; set; }

    public int Points { get; set; }

    public List<AiGeneratedAnswerOptionDto> Options { get; set; }
        = new();

    public string SourceRef { get; set; } = string.Empty;

    public string Evidence { get; set; } = string.Empty;
}
