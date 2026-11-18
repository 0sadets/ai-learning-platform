using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.TestQuestions;

public sealed class UpdateQuestionConceptLinksDto
{
    [Required]
    public List<int> KnowledgeConceptIds { get; set; } = new();
}