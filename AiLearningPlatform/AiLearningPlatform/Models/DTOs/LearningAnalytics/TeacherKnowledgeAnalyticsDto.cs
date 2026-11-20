namespace AiLearningPlatform.Models.DTOs.LearningAnalytics;

public sealed class TeacherKnowledgeAnalyticsDto
{
    public int CourseId { get; set; }
    public int GraphRevision { get; set; }
    public DateTime CalculatedAtUtc { get; set; }
    public bool HasCurrentTopics { get; set; }

    public TeacherAnalyticsSummaryDto Summary { get; set; } = new();

    public List<TeacherConceptAnalyticsDto> Concepts { get; set; } = new();
    public List<TeacherTopicAnalyticsDto> Topics { get; set; } = new();
    public List<TeacherStudentAnalyticsDto> Students { get; set; } = new();
    public List<TeacherQuestionAnalyticsDto> Questions { get; set; } = new();
    public List<TeacherAnalyticsFindingDto> Findings { get; set; } = new();

    public List<string> Warnings { get; set; } = new();
}

public sealed class TeacherAnalyticsSummaryDto
{
    public int EnrolledStudents { get; set; }
    public int StudentsWithCompletedTests { get; set; }
    public int CompletedAttempts { get; set; }
    public int LatestCompletedAttempts { get; set; }
    public int ExcludedLatestAttempts { get; set; }

    public decimal? AverageTestPercent { get; set; }

    public int AssessedConcepts { get; set; }
    public int GroupDifficultyCases { get; set; }
    public int IndividualDifficultyCases { get; set; }
    public int QuestionsForReview { get; set; }
}

public sealed class TeacherConceptAnalyticsDto
{
    public int ConceptId { get; set; }
    public string Name { get; set; } = "";

    public decimal? AverageMasteryPercent { get; set; }

    public int StudentsAssessed { get; set; }
    public int QuestionsCount { get; set; }
    public string DataStatus { get; set; } = "NoData";

    public bool HasGroupDifficulty { get; set; }
}

public sealed class TeacherTopicAnalyticsDto
{
    public int TopicId { get; set; }
    public string Name { get; set; } = "";

    public int TotalConcepts { get; set; }
    public int AssessedConcepts { get; set; }

    public decimal? AverageMasteryPercent { get; set; }

    public string DataStatus { get; set; } = "NoData";
    public List<int> ConceptIds { get; set; } = new();
}

public sealed class TeacherStudentAnalyticsDto
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";

    public int CompletedTests { get; set; }
    public decimal? AverageTestPercent { get; set; }

    public int AssessedConcepts { get; set; }
    public int IndividualDifficultyCases { get; set; }
}

public sealed class TeacherQuestionAnalyticsDto
{
    public int QuestionId { get; set; }
    public int TestId { get; set; }
    public string Text { get; set; } = "";

    public int ParticipantsCount { get; set; }
    public int CorrectCount { get; set; }
    public int IncorrectCount { get; set; }
    public int UnansweredCount { get; set; }

    public decimal? ErrorPercent { get; set; }

    public List<int> HistoricalConceptIds { get; set; } = new();
    public List<int> CurrentConceptIds { get; set; } = new();

    public List<TeacherWrongOptionDto> WrongOptions { get; set; } = new();

    public bool NeedsReview { get; set; }
    public decimal? ErrorContrastPercent { get; set; }
}

public sealed class TeacherWrongOptionDto
{
    public int OptionId { get; set; }
    public string Text { get; set; } = "";
    public int SelectedCount { get; set; }
}

public sealed class TeacherAnalyticsFindingDto
{
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Explanation { get; set; } = "";
    public string RecommendedAction { get; set; } = "";

    public int? ConceptId { get; set; }
    public int? QuestionId { get; set; }
    public int? UserId { get; set; }

    public string EvidenceLevel { get; set; } = "Preliminary";
}