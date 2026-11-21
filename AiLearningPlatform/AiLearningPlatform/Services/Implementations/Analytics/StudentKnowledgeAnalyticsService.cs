
using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.LearningAnalytics;
using AiLearningPlatform.Services.Implementations.Analytics;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class StudentKnowledgeAnalyticsService
    : IStudentKnowledgeAnalyticsService
{
    private readonly IRepository<Course> _courseRepository;
    private readonly IRepository<Enrollment> _enrollmentRepository;
    private readonly IRepository<CourseKnowledgeGraph> _graphRepository;
    private readonly IRepository<KnowledgeConcept> _conceptRepository;
    private readonly IRepository<TestAttempt> _testAttemptRepository;
    private readonly IRepository<Test> _testRepository;
    private readonly IRepository<TestAttemptConceptAssessment> _assessmentRepository;
    private readonly IRepository<KnowledgeRelation> _relationRepository;
    private readonly IRepository<KnowledgeConceptEvidence> _evidenceRepository;
    private readonly IRepository<KnowledgeTopic> _topicRepository;
    private readonly IRepository<KnowledgeTopicConcept> _topicConceptRepository;

    public StudentKnowledgeAnalyticsService(
        IRepository<Course> courseRepository,
        IRepository<Enrollment> enrollmentRepository,
        IRepository<CourseKnowledgeGraph> graphRepository,
        IRepository<KnowledgeConcept> conceptRepository,
        IRepository<TestAttempt> testAttemptRepository,
        IRepository<Test> testRepository,
        IRepository<TestAttemptConceptAssessment> assessmentRepository,
        IRepository<KnowledgeRelation> relationRepository,
        IRepository<KnowledgeConceptEvidence> evidenceRepository,
        IRepository<KnowledgeTopic> topicRepository,
        IRepository<KnowledgeTopicConcept> topicConceptRepository)
    {
        _courseRepository = courseRepository;
        _enrollmentRepository = enrollmentRepository;
        _graphRepository = graphRepository;
        _conceptRepository = conceptRepository;
        _testAttemptRepository = testAttemptRepository;
        _testRepository = testRepository;
        _assessmentRepository = assessmentRepository;
        _relationRepository = relationRepository;
        _evidenceRepository = evidenceRepository;
        _topicRepository = topicRepository;
        _topicConceptRepository = topicConceptRepository;
    }

    public async Task<StudentKnowledgeAnalyticsDto> GetAsync(
        int courseId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var course = await _courseRepository.Query()
            .AsNoTracking()
            .Where(x => x.Id == courseId && !x.IsArchived)
            .Select(x => new
            {
                x.Id,
                x.CreatedByUserId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (course == null)
            throw new KeyNotFoundException("Курс не знайдено.");

        if (course.CreatedByUserId != userId)
        {
            var isEnrolled = await _enrollmentRepository.Query()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == userId,
                    cancellationToken);

            if (!isEnrolled)
                throw new ForbiddenException(
                    "Ви не є учасником цього курсу.");
        }

        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new
            {
                x.Id,
                x.Revision
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (graph == null)
            throw new KeyNotFoundException(
                "Для курсу ще не створено граф знань.");

        var result = new StudentKnowledgeAnalyticsDto
        {
            CourseId = courseId,
            GraphRevision = graph.Revision,
            CalculatedAtUtc = DateTime.UtcNow
        };

        var concepts = await _conceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Description
            })
            .ToListAsync(cancellationToken);

        var activeConceptIds = concepts
            .Select(x => x.Id)
            .ToHashSet();

        var attempts = await _testAttemptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.Test.CourseId == courseId &&
                x.Status == TestAttemptStatus.Completed)
            .Select(x => new
            {
                x.Id,
                x.TestId,
                TestTitle = x.Test.Title,
                x.CompletedAt,
                x.Percentage,
                x.KnowledgeAssessmentsCaptured
            })
            .ToListAsync(cancellationToken);

        var availableTestIds = await _testRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseId == courseId &&
                x.IsPublished &&
                !x.IsArchived)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        var completedTestIds = attempts
            .Select(x => x.TestId)
            .ToHashSet();

        var totalAvailableTests = availableTestIds.Length;

        var completedAvailableTests = availableTestIds
            .Count(id => completedTestIds.Contains(id));

        var notCompletedAvailableTests =
            totalAvailableTests - completedAvailableTests;

        decimal? completionPercent = totalAvailableTests > 0
            ? Math.Round(
                completedAvailableTests * 100m / totalAvailableTests,
                1,
                MidpointRounding.AwayFromZero)
            : null;

        result.TestProgress = new StudentCourseTestProgressDto
        {
            TotalAvailableTests = totalAvailableTests,
            CompletedAvailableTests = completedAvailableTests,
            NotCompletedAvailableTests = notCompletedAvailableTests,
            CompletionPercent = completionPercent
        };

        var latestAttempts = attempts
            .GroupBy(x => x.TestId)
            .Select(group => group
                .OrderByDescending(x => x.CompletedAt)
                .ThenByDescending(x => x.Id)
                .First())
            .ToArray();

        var includedAttemptIds = latestAttempts
            .Where(x => x.KnowledgeAssessmentsCaptured)
            .Select(x => x.Id)
            .ToArray();

        var assessments = await _assessmentRepository.Query()
            .AsNoTracking()
            .Where(x =>
                includedAttemptIds.Contains(x.TestAttemptId))
            .ToListAsync(cancellationToken);

        var assessmentsByConcept = assessments
            .Where(x =>
                activeConceptIds.Contains(x.KnowledgeConceptId))
            .ToLookup(x => x.KnowledgeConceptId);

        var conceptResults = new List<ConceptMasteryDto>();

        foreach (var concept in concepts)
        {
            var observations = assessmentsByConcept[concept.Id]
                .ToArray();

            var calculation =
                ConceptMasteryCalculator.Calculate(observations);

            conceptResults.Add(new ConceptMasteryDto
            {
                ConceptId = concept.Id,
                Name = concept.Name,
                Description = concept.Description,

                ObservedMasteryPercent = calculation.Percent,
                QuestionsCount = calculation.QuestionsCount,
                AnsweredQuestionsCount = calculation.AnsweredCount,
                CorrectAnswersCount = calculation.CorrectCount,
                DataStatus = calculation.DataStatus,

                TestsCount = observations
                    .Select(x => x.TestAttemptId)
                    .Distinct()
                    .Count()
            });
        }

        var conceptById = conceptResults
            .ToDictionary(x => x.ConceptId);

        var relations = await _relationRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.Type == KnowledgeRelationType.PrerequisiteFor &&
                x.SourceConcept.CourseKnowledgeGraphId == graph.Id &&
                x.TargetConcept.CourseKnowledgeGraphId == graph.Id &&
                x.SourceConcept.IsActive &&
                x.TargetConcept.IsActive)
            .Select(x => new
            {
                x.SourceConceptId,
                x.TargetConceptId
            })
            .ToListAsync(cancellationToken);

        foreach (var concept in conceptResults)
        {
            var prerequisites = relations
                .Where(x =>
                    x.TargetConceptId == concept.ConceptId)
                .Select(x => x.SourceConceptId)
                .Distinct()
                .Where(conceptById.ContainsKey)
                .Select(id => conceptById[id])
                .Where(x =>
                    x.DataStatus == "Sufficient" &&
                    x.ObservedMasteryPercent.HasValue)
                .ToArray();

            if (prerequisites.Length > 0)
            {
                var weakest = prerequisites.Min(x =>
                    x.ObservedMasteryPercent!.Value);

                concept.PrerequisiteRiskPercent =
                    100m - weakest;

                concept.WeakPrerequisiteConceptIds = prerequisites
                    .Where(x =>
                        x.ObservedMasteryPercent < 60m)
                    .Select(x => x.ConceptId)
                    .ToList();
            }

            concept.ReviewPriority = GetReviewPriority(concept);
        }

        var conceptIds = activeConceptIds.ToArray();

        var evidenceRows = await _evidenceRepository.Query()
            .AsNoTracking()
            .Where(x =>
                conceptIds.Contains(x.KnowledgeConceptId))
            .OrderBy(x => x.KnowledgeConceptId)
            .ThenBy(x => x.CourseMaterialId)
            .ThenBy(x => x.ChunkIndex)
            .Select(x => new
            {
                x.KnowledgeConceptId,
                x.CourseMaterialId,
                MaterialTitle = x.Material.Title,
                x.ChunkIndex,
                x.Excerpt
            })
            .ToListAsync(cancellationToken);

        var evidenceLookup = evidenceRows
            .ToLookup(x => x.KnowledgeConceptId);

        foreach (var concept in conceptResults)
        {
            concept.Materials = evidenceLookup[concept.ConceptId]
                .GroupBy(x => x.CourseMaterialId)
                .Select(x => x.First())
                .Take(3)
                .Select(x => new ConceptMaterialReferenceDto
                {
                    MaterialId = x.CourseMaterialId,
                    MaterialTitle = x.MaterialTitle,
                    ChunkIndex = x.ChunkIndex,
                    Excerpt = x.Excerpt
                })
                .ToList();
        }

        var topicRows = await _topicRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .Select(x => new
            {
                x.Id,
                x.Name
            })
            .ToListAsync(cancellationToken);

        result.HasCurrentTopics = topicRows.Count > 0;

        var topicIds = topicRows
            .Select(x => x.Id)
            .ToArray();

        var topicLinks = await _topicConceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                topicIds.Contains(x.KnowledgeTopicId) &&
                activeConceptIds.Contains(x.KnowledgeConceptId))
            .Select(x => new
            {
                x.KnowledgeTopicId,
                x.KnowledgeConceptId
            })
            .ToListAsync(cancellationToken);

        var topicLookup = topicLinks
            .ToLookup(x => x.KnowledgeTopicId);

        foreach (var topic in topicRows)
        {
            var topicConceptIds = topicLookup[topic.Id]
                .Select(x => x.KnowledgeConceptId)
                .Distinct()
                .ToArray();

            var members = topicConceptIds
                .Where(conceptById.ContainsKey)
                .Select(id => conceptById[id])
                .ToArray();

            var assessed = members
                .Where(x =>
                    x.ObservedMasteryPercent.HasValue)
                .ToArray();

            decimal? topicMastery = assessed.Length > 0
                ? Math.Round(
                    assessed.Average(x =>
                        x.ObservedMasteryPercent!.Value),
                    1,
                    MidpointRounding.AwayFromZero)
                : null;

            var sufficientCount = members
                .Count(x => x.DataStatus == "Sufficient");

            var topicStatus = assessed.Length == 0
                ? "NoData"
                : assessed.Length == members.Length &&
                  sufficientCount == members.Length
                    ? "Sufficient"
                    : "Limited";

            result.Topics.Add(new TopicMasteryDto
            {
                TopicId = topic.Id,
                Name = topic.Name,

                TotalConcepts = members.Length,
                AssessedConcepts = assessed.Length,
                SufficientlyAssessedConcepts = sufficientCount,

                ObservedMasteryPercent = topicMastery,
                DataStatus = topicStatus,

                ConceptIds = topicConceptIds.ToList()
            });
        }

        result.Concepts = conceptResults;

        result.Recommendations = conceptResults
            .Where(x =>
                x.ObservedMasteryPercent.HasValue &&
                (
                    x.ReviewPriority == "High" ||
                    x.ReviewPriority == "Medium" ||
                    (
                        x.DataStatus == "Limited" &&
                        x.ObservedMasteryPercent.Value < 60m
                    )
                ))
            .OrderBy(x =>
                x.DataStatus == "Sufficient" ? 0 : 1)
            .ThenBy(x => x.ObservedMasteryPercent)
            .Take(5)
            .Select(x => new StudyRecommendationDto
            {
                ConceptId = x.ConceptId,
                ConceptName = x.Name,

                Priority = x.DataStatus == "Limited"
                    ? "Preliminary"
                    : x.ReviewPriority,

                ObservedMasteryPercent =
                    x.ObservedMasteryPercent,

                Reason = x.DataStatus == "Limited"
                    ? "За доступними відповідями виявлено труднощі " +
                      "з цим поняттям. Рекомендуємо повторити " +
                      "матеріал. Висновок попередній, оскільки " +
                      "кількість перевірочних питань обмежена."
                    : x.ObservedMasteryPercent < 60m
                        ? "За результатами виконаних завдань " +
                          "це поняття потребує повторення."
                        : x.PrerequisiteRiskPercent >= 40m
                            ? "Рекомендовано перевірити знання " +
                              "навчальних передумов цього поняття."
                            : "Рекомендовано додатково " +
                              "закріпити це поняття.",

                Materials = x.Materials.ToList()
            })
            .ToList();

        result.Summary = new StudentKnowledgeSummaryDto
        {
            TotalConcepts = conceptResults.Count,

            AssessedConcepts = conceptResults
                .Count(x =>
                    x.ObservedMasteryPercent.HasValue),

            SufficientlyAssessedConcepts = conceptResults
                .Count(x =>
                    x.DataStatus == "Sufficient"),

            ConceptsNeedingReview = conceptResults
                .Count(x =>
                    x.ReviewPriority == "High" ||
                    x.ReviewPriority == "Medium"),

            PreliminaryConceptsNeedingReview = conceptResults
                .Count(x =>
                    x.DataStatus == "Limited" &&
                    x.ObservedMasteryPercent < 60m),

            CompletedTests = attempts
                .Select(x => x.TestId)
                .Distinct()
                .Count(),

            CompletedAttempts = attempts.Count,

            ExcludedLatestAttempts = latestAttempts
                .Count(x => !x.KnowledgeAssessmentsCaptured)
        };

        result.AttemptHistory = attempts
            .OrderByDescending(x => x.CompletedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new KnowledgeAttemptHistoryDto
            {
                AttemptId = x.Id,
                TestId = x.TestId,
                TestTitle = x.TestTitle,
                CompletedAtUtc = x.CompletedAt,
                Percentage = x.Percentage,
                HasKnowledgeSnapshot =
                    x.KnowledgeAssessmentsCaptured
            })
            .ToList();

        if (result.Summary.ExcludedLatestAttempts > 0)
        {
            result.Warnings.Add(
                "Частина раніше завершених тестів не має " +
                "історичних прив'язок до понять і не " +
                "враховується в оцінках засвоєння.");
        }

        if (assessments.Any(x =>
            x.GraphRevision != graph.Revision))
        {
            result.Warnings.Add(
                "Граф знань змінювався після деяких " +
                "проходжень тестів. Результати зіставлено " +
                "лише з поняттями, які залишаються активними.");
        }

        if (!result.HasCurrentTopics)
        {
            result.Warnings.Add(
                "Для поточної ревізії графа немає " +
                "актуальної тематичної структури.");
        }

        return result;
    }

    private static string GetReviewPriority(
        ConceptMasteryDto concept)
    {
        if (concept.DataStatus == "NoData")
            return "NotAssessed";

        if (concept.DataStatus == "Limited")
            return "InsufficientData";

        if (concept.ObservedMasteryPercent < 60m)
            return "High";

        if (concept.ObservedMasteryPercent < 80m ||
            concept.PrerequisiteRiskPercent >= 40m)
        {
            return "Medium";
        }

        return "Low";
    }
}
