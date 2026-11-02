using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities
{
    public class CourseMaterial
    {
        public int Id { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;

        public string Title { get; set; } = null!;

        public CourseMaterialType Type { get; set; }
        // Для текстового матеріалу
        public string? TextContent { get; set; }
        // Для зовнішнього посилання
        public string? Url { get; set; }

        // Для файлу в Cloudflare R2
        public string? StorageKey { get; set; }

        public string? OriginalFileName { get; set; }

        public string? ContentType { get; set; }

        public long? FileSize { get; set; }
        public int? PageCount { get; set; }

        // інше
        public int Order { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
