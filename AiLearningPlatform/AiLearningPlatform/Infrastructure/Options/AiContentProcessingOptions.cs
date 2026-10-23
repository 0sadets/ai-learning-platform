namespace AiLearningPlatform.Infrastructure.Options
{
    public sealed class AiContentProcessingOptions
    {
        public const string SectionName = "Ai:ContentProcessing";

        public int ChunkSizeChars { get; set; } = 2400;

        public int ChunkOverlapChars { get; set; } = 300;

        public int MaxChunksPerMaterial { get; set; } = 100;

        public int MaxTextCharacters { get; set; } = 200_000;

        public long MaxFileBytes { get; set; } =
            20L * 1024 * 1024;

        public int MaxPdfPages { get; set; } = 150;
    }
}
