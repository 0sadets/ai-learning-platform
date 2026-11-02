
namespace AiLearningPlatform.Infrastructure.Options;

public sealed class AiOptions
{
    public const string SectionName = "Ai";

    public string DefaultModel { get; set; } = "gemini-lite";

    public AiProviderOptions Gemini { get; set; } = new();

    public AiProviderOptions OpenRouter { get; set; } = new();
    public AiProviderOptions OpenAI { get; set; } = new();

    public bool GenerationEnabled { get; set; } = false;

    public Dictionary<string, AiModelOptions> Models { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class AiProviderOptions
{
    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;
}

public sealed class AiModelOptions
{
    public string Provider { get; set; } = string.Empty;

    public string ModelId { get; set; } = string.Empty;
}
