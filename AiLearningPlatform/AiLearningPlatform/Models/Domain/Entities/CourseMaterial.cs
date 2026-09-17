using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities
{
    public class CourseMaterial
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public string Title { get; set; } = null!;

        public CourseMaterialType Type { get; set; }

        public string? TextContent { get; set; }

        public string? Url { get; set; }

        public string? FilePath { get; set; }

        public int Order { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Course Course { get; set; } = null!;
    }
}
