
namespace AiLearningPlatform.Models.DTOs.Ai;

public sealed record AiGenerationProgressUpdate(
    int GeneratedQuestionsCount,
    int CurrentBatchIndex,
    int TotalBatches,
    int LlmCallsCount,
    long PromptTokensCount,
    long CompletionTokensCount,
    string? ModelId,
    string? CheckpointJson,
    string? ResultJson
);
