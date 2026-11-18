using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.TestQuestions
{
    public class QuestionDto
    {
        public int Id { get; set; }
        public int TestId { get; set; }

        public string Text { get; set; } = null!;

        public QuestionType Type { get; set; }

        public int Points { get; set; }

        public int Order { get; set; }

        public List<AnswerOptionDto> AnswerOptions
        { get; set; } = new();


        public bool IsAiGenerated { get; set; }

        public int? SourceMaterialId { get; set; }

        public string? SourceMaterialTitle { get; set; }

        public int? SourceChunkIndex { get; set; }

        public string? SourceExcerpt { get; set; }
        public List<int> KnowledgeConceptIds { get; set; } = new();


    }
}