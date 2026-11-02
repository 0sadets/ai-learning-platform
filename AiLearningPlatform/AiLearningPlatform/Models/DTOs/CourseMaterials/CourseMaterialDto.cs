using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.CourseMaterials
{
    public class CourseMaterialDto
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public string Title { get; set; } = null!;

        public CourseMaterialType Type { get; set; }

        public string? TextContent { get; set; }

        public string? Url { get; set; }

        public string? FileUrl { get; set; }

        public string? OriginalFileName { get; set; }

        public string? ContentType { get; set; }

        public long? FileSize { get; set; }
        public int? PageCount { get; set; }
        public int Order { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
