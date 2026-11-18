namespace AiLearningPlatform.Models.DTOs.TestQuestions;

public sealed class TestConceptSuggestionsDto
{
    public int TestId { get; set; }

    public List<QuestionConceptSuggestionDto> Suggestions
    { get; set; } = new();
}

public sealed class QuestionConceptSuggestionDto
{
    public int QuestionId { get; set; }

    public List<int> ConceptIds { get; set; } = new();
}