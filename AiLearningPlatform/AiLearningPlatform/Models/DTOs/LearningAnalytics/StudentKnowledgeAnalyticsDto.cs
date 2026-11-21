namespace AiLearningPlatform.Models.DTOs.LearningAnalytics;

public sealed class StudentKnowledgeAnalyticsDto
{
    public int CourseId { get; set; }
    public int GraphRevision { get; set; }
    public DateTime CalculatedAtUtc { get; set; }

    public bool HasCurrentTopics { get; set; }

    public StudentKnowledgeSummaryDto Summary { get; set; } = new();

    public StudentCourseTestProgressDto TestProgress { get; set; } = new();
    public List<ConceptMasteryDto> Concepts { get; set; } = new();
    public List<TopicMasteryDto> Topics { get; set; } = new();

    public List<StudyRecommendationDto> Recommendations
    { get; set; } = new();

    public List<KnowledgeAttemptHistoryDto> AttemptHistory
    { get; set; } = new();

    public List<string> Warnings { get; set; } = new();
}

public sealed class StudentKnowledgeSummaryDto
{
    public int TotalConcepts { get; set; }
    public int AssessedConcepts { get; set; }
    public int SufficientlyAssessedConcepts { get; set; }
    public int ConceptsNeedingReview { get; set; }

    public int CompletedTests { get; set; }
    public int CompletedAttempts { get; set; }
    public int ExcludedLatestAttempts { get; set; }

    public int PreliminaryConceptsNeedingReview { get; set; }
}


public sealed class StudentCourseTestProgressDto
{
    public int TotalAvailableTests { get; set; }

    public int CompletedAvailableTests { get; set; }

    public int NotCompletedAvailableTests { get; set; }

    public decimal? CompletionPercent { get; set; }
}

public sealed class ConceptMasteryDto
{
    public int ConceptId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    public decimal? ObservedMasteryPercent { get; set; }

    public int QuestionsCount { get; set; }
    public int AnsweredQuestionsCount { get; set; }
    public int CorrectAnswersCount { get; set; }
    public int TestsCount { get; set; }

    public string DataStatus { get; set; } = "NoData";

    public decimal? PrerequisiteRiskPercent { get; set; }

    public List<int> WeakPrerequisiteConceptIds
    { get; set; } = new();

    public string ReviewPriority { get; set; } = "NotAssessed";

    public List<ConceptMaterialReferenceDto> Materials
    { get; set; } = new();
}

public sealed class ConceptMaterialReferenceDto
{
    public int MaterialId { get; set; }
    public string MaterialTitle { get; set; } = "";
    public int ChunkIndex { get; set; }
    public string Excerpt { get; set; } = "";
}

public sealed class TopicMasteryDto
{
    public int TopicId { get; set; }
    public string Name { get; set; } = "";

    public int TotalConcepts { get; set; }
    public int AssessedConcepts { get; set; }
    public int SufficientlyAssessedConcepts { get; set; }

    public decimal? ObservedMasteryPercent { get; set; }

    public string DataStatus { get; set; } = "NoData";

    public List<int> ConceptIds { get; set; } = new();
}

public sealed class StudyRecommendationDto
{
    public int ConceptId { get; set; }
    public string ConceptName { get; set; } = "";

    public string Priority { get; set; } = "";
    public string Reason { get; set; } = "";

    public decimal? ObservedMasteryPercent { get; set; }

    public List<ConceptMaterialReferenceDto> Materials
    { get; set; } = new();
}

public sealed class KnowledgeAttemptHistoryDto
{
    public int AttemptId { get; set; }
    public int TestId { get; set; }
    public string TestTitle { get; set; } = "";

    public DateTime? CompletedAtUtc { get; set; }
    public decimal? Percentage { get; set; }

    public bool HasKnowledgeSnapshot { get; set; }
}