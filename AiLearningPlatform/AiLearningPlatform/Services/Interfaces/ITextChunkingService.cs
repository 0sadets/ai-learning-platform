using AiLearningPlatform.Models.DTOs.Ai;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ITextChunkingService
    {
        TextChunkingResult Split(
            string text,
            CancellationToken cancellationToken = default);
    }
}
