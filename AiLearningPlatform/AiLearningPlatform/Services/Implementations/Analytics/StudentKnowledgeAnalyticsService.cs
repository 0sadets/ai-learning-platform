using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.LearningAnalytics;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class StudentKnowledgeAnalyticsService
    : IStudentKnowledgeAnalyticsService
{
    private readonly ApplicationDbContext _db;

    public StudentKnowledgeAnalyticsService(
        ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<StudentKnowledgeAnalyticsDto> GetAsync(
        int courseId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var course = await _db.Set<Course>()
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
            var isEnrolled = await _db.Set<Enrollment>()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == userId,
                    cancellationToken);

            if (!isEnrolled)
                throw new ForbiddenException(
                    "Ви не є учасником цього курсу.");
        }

        var graph = await _db.Set<CourseKnowledgeGraph>()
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

        var concepts = await _db.Set<KnowledgeConcept>()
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

        var attempts = await _db.Set<TestAttempt>()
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

        var assessments = await _db
            .Set<TestAttemptConceptAssessment>()
            .AsNoTracking()
            .Where(x =>
                includedAttemptIds.Contains(x.TestAttemptId))
            .ToListAsync(cancellationToken);

        var assessmentsByConcept = assessments
            .Where(x => activeConceptIds.Contains(
                x.KnowledgeConceptId))
            .ToLookup(x => x.KnowledgeConceptId);

        var conceptResults = new List<ConceptMasteryDto>();

        foreach (var concept in concepts)
        {
            var observations = assessmentsByConcept[concept.Id]
                .ToArray();

            var questionsCount = observations
                .Select(x => x.QuestionId)
                .Distinct()
                .Count();

            decimal? mastery = null;

            if (questionsCount > 0)
            {
                var totalWeight = observations.Sum(x =>
                    (decimal)x.QuestionPoints /
                    Math.Max(1, x.LinkedConceptsCount));

                var earnedWeight = observations
                    .Where(x => x.IsCorrect)
                    .Sum(x =>
                        (decimal)x.QuestionPoints /
                        Math.Max(1, x.LinkedConceptsCount));

                if (totalWeight > 0)
                {
                    mastery = Math.Round(
                        earnedWeight * 100m / totalWeight,
                        1,
                        MidpointRounding.AwayFromZero);
                }
            }

            var dataStatus = questionsCount switch
            {
                0 => "NoData",
                < 3 => "Limited",
                _ => "Sufficient"
            };

            conceptResults.Add(new ConceptMasteryDto
            {
                ConceptId = concept.Id,
                Name = concept.Name,
                Description = concept.Description,

                ObservedMasteryPercent = mastery,

                QuestionsCount = questionsCount,
                AnsweredQuestionsCount = observations
                    .Count(x => x.IsAnswered),
                CorrectAnswersCount = observations
                    .Count(x => x.IsCorrect),

                TestsCount = observations
                    .Select(x => x.TestAttemptId)
                    .Distinct()
                    .Count(),

                DataStatus = dataStatus
            });
        }

        var conceptById = conceptResults
            .ToDictionary(x => x.ConceptId);

        var relations = await _db.Set<KnowledgeRelation>()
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
                .Where(x => x.TargetConceptId == concept.ConceptId)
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
                    .Where(x => x.ObservedMasteryPercent < 60m)
                    .Select(x => x.ConceptId)
                    .ToList();
            }

            concept.ReviewPriority = GetReviewPriority(concept);
        }

        var conceptIds = activeConceptIds.ToArray();

        var evidenceRows = await _db
            .Set<KnowledgeConceptEvidence>()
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

        var topicRows = await _db.Set<KnowledgeTopic>()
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

        var topicLinks = await _db.Set<KnowledgeTopicConcept>()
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
                .Where(x => x.ObservedMasteryPercent.HasValue)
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
                x.DataStatus == "Sufficient" &&
                (x.ReviewPriority == "High" ||
                 x.ReviewPriority == "Medium"))
            .OrderBy(x => x.ReviewPriority == "High" ? 0 : 1)
            .ThenBy(x => x.ObservedMasteryPercent)
            .Take(5)
            .Select(x => new StudyRecommendationDto
            {
                ConceptId = x.ConceptId,
                ConceptName = x.Name,
                Priority = x.ReviewPriority,
                ObservedMasteryPercent =
                    x.ObservedMasteryPercent,

                Reason = x.ObservedMasteryPercent < 60m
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
                .Count(x => x.ObservedMasteryPercent.HasValue),

            SufficientlyAssessedConcepts = conceptResults
                .Count(x => x.DataStatus == "Sufficient"),

            ConceptsNeedingReview = conceptResults
                .Count(x =>
                    x.ReviewPriority == "High" ||
                    x.ReviewPriority == "Medium"),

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