
namespace AiLearningPlatform.Services.Exceptions;

public sealed class LlmProviderException : Exception
{
    public LlmProviderException(string message)
        : base(message)
    {
    }
}
