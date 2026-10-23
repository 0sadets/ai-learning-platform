
namespace AiLearningPlatform.Models.DTOs.Ai;


public sealed record LlmGenerationRequest(
    string ModelKey,
    string SystemPrompt,
    string UserPrompt,
    int MaxOutputTokens = 2048,
    object? ResponseFormat = null
);


public sealed record LlmGenerationResult(
    string Provider,
    string ModelId,
    string Content,
    int? PromptTokens,
    int? CompletionTokens,
    long DurationMs
);

public sealed class LlmTestRequestDto
{
    public string ModelKey { get; set; } = "gemini-lite";

    public string Prompt { get; set; } = string.Empty;
}
