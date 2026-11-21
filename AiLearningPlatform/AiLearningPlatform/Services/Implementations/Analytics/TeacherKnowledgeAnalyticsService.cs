using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.LearningAnalytics;
using AiLearningPlatform.Services.Implementations.Analytics;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations;

public sealed class TeacherKnowledgeAnalyticsService
    : ITeacherKnowledgeAnalyticsService
{
    private const int MinStudentsForGroupConclusions = 5;
    private const int MinQuestions = 3;

    private readonly IRepository<Course> _courseRepository;
    private readonly IRepository<Enrollment> _enrollmentRepository;
    private readonly IRepository<CourseKnowledgeGraph> _graphRepository;
    private readonly IRepository<KnowledgeConcept> _conceptRepository;
    private readonly IRepository<TestAttempt> _attemptRepository;
    private readonly IRepository<TestAttemptConceptAssessment> _assessmentRepository;
    private readonly IRepository<Test> _testRepository;
    private readonly IRepository<Question> _questionRepository;
    private readonly IRepository<StudentAnswer> _studentAnswerRepository;
    private readonly IRepository<KnowledgeTopic> _topicRepository;
    private readonly IRepository<KnowledgeTopicConcept> _topicConceptRepository;
    private readonly IStudentKnowledgeAnalyticsService _studentAnalytics;

    public TeacherKnowledgeAnalyticsService(
        IRepository<Course> courseRepository,
        IRepository<Enrollment> enrollmentRepository,
        IRepository<CourseKnowledgeGraph> graphRepository,
        IRepository<KnowledgeConcept> conceptRepository,
        IRepository<TestAttempt> attemptRepository,
        IRepository<TestAttemptConceptAssessment> assessmentRepository,
        IRepository<Test> testRepository,
        IRepository<Question> questionRepository,
        IRepository<StudentAnswer> studentAnswerRepository,
        IRepository<KnowledgeTopic> topicRepository,
        IRepository<KnowledgeTopicConcept> topicConceptRepository,
        IStudentKnowledgeAnalyticsService studentAnalytics)
    {
        _courseRepository = courseRepository;
        _enrollmentRepository = enrollmentRepository;
        _graphRepository = graphRepository;
        _conceptRepository = conceptRepository;
        _attemptRepository = attemptRepository;
        _assessmentRepository = assessmentRepository;
        _testRepository = testRepository;
        _questionRepository = questionRepository;
        _studentAnswerRepository = studentAnswerRepository;
        _topicRepository = topicRepository;
        _topicConceptRepository = topicConceptRepository;
        _studentAnalytics = studentAnalytics;
    }

    public async Task<StudentKnowledgeAnalyticsDto> GetStudentAsync(
        int courseId,
        int studentId,
        int teacherUserId,
        CancellationToken cancellationToken = default)
    {
        var course = await _courseRepository.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == courseId && !x.IsArchived,
                cancellationToken);

        if (course == null)
            throw new KeyNotFoundException("Курс не знайдено.");

        if (course.CreatedByUserId != teacherUserId)
            throw new ForbiddenException(
                "Аналітика доступна лише власнику курсу.");

        var isEnrolled = await _enrollmentRepository.Query()
            .AsNoTracking()
            .AnyAsync(x =>
                x.CourseId == courseId &&
                x.UserId == studentId,
                cancellationToken);

        if (!isEnrolled)
            throw new KeyNotFoundException(
                "Студента не знайдено серед учасників курсу.");

        return await _studentAnalytics.GetAsync(
            courseId,
            studentId,
            cancellationToken);
    }

    public async Task<TeacherKnowledgeAnalyticsDto> GetOverviewAsync(
        int courseId,
        int teacherUserId,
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

        if (course.CreatedByUserId != teacherUserId)
            throw new ForbiddenException(
                "Аналітика доступна лише власнику курсу.");

        var graph = await _graphRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => new { x.Id, x.Revision })
            .FirstOrDefaultAsync(cancellationToken);

        if (graph == null)
            throw new KeyNotFoundException(
                "Для курсу ще не створено граф знань.");

        var result = new TeacherKnowledgeAnalyticsDto
        {
            CourseId = courseId,
            GraphRevision = graph.Revision,
            CalculatedAtUtc = DateTime.UtcNow
        };

        var conceptRows = await _conceptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);

        var activeConceptIds = conceptRows
            .Select(x => x.Id)
            .ToHashSet();

        var attempts = await _attemptRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.Test.CourseId == courseId &&
                x.Status == TestAttemptStatus.Completed)
            .Select(x => new AttemptRow(
                x.Id,
                x.TestId,
                x.UserId,
                x.User.FirstName,
                x.User.LastName,
                x.CompletedAt,
                x.Percentage,
                x.KnowledgeAssessmentsCaptured))
            .ToListAsync(cancellationToken);

        var latestAttempts = attempts
            .GroupBy(x => (x.UserId, x.TestId))
            .Select(group => group
                .OrderByDescending(x => x.CompletedAt)
                .ThenByDescending(x => x.Id)
                .First())
            .ToArray();

        var attemptsById = latestAttempts
            .ToDictionary(x => x.Id);

        var latestAttemptIds = latestAttempts
            .Select(x => x.Id)
            .ToArray();

        var snapshotAttemptIds = latestAttempts
            .Where(x => x.HasSnapshot)
            .Select(x => x.Id)
            .ToArray();

        var assessments = await _assessmentRepository.Query()
            .AsNoTracking()
            .Where(x =>
                snapshotAttemptIds.Contains(x.TestAttemptId) &&
                activeConceptIds.Contains(x.KnowledgeConceptId))
            .ToListAsync(cancellationToken);

        var testIds = await _testRepository.Query()
            .AsNoTracking()
            .Where(x => x.CourseId == courseId)
            .Select(x => x.Id)
            .ToArrayAsync(cancellationToken);

        var questions = await _questionRepository.Query()
            .AsNoTracking()
            .AsSplitQuery()
            .Where(x => testIds.Contains(x.TestId))
            .Include(x => x.AnswerOptions)
            .Include(x => x.KnowledgeConceptLinks)
            .OrderBy(x => x.TestId)
            .ThenBy(x => x.Order)
            .ToListAsync(cancellationToken);

        var answers = await _studentAnswerRepository.Query()
            .AsNoTracking()
            .Where(x =>
                latestAttemptIds.Contains(x.TestAttemptId))
            .Include(x => x.SelectedOptions)
            .ToListAsync(cancellationToken);

        var answersByKey = answers.ToDictionary(
            x => (x.TestAttemptId, x.QuestionId));

        var attemptsByTest = latestAttempts
            .ToLookup(x => x.TestId);

        foreach (var question in questions)
        {
            var participants = attemptsByTest[question.TestId]
                .ToArray();

            var correctCount = participants.Count(x =>
                answersByKey.TryGetValue(
                    (x.Id, question.Id), out var answer) &&
                answer.IsCorrect == true);

            var answeredCount = participants.Count(x =>
                answersByKey.TryGetValue(
                    (x.Id, question.Id), out var answer) &&
                answer.SelectedOptions.Any());

            var wrongOptions = question.AnswerOptions
                .Where(x => !x.IsCorrect)
                .OrderBy(x => x.Order)
                .Select(option => new TeacherWrongOptionDto
                {
                    OptionId = option.Id,
                    Text = option.Text,
                    SelectedCount = participants.Count(p =>
                        answersByKey.TryGetValue(
                            (p.Id, question.Id),
                            out var studentAnswer) &&
                        studentAnswer.SelectedOptions.Any(x =>
                            x.AnswerOptionId == option.Id))
                })
                .ToList();

            var historicalConceptIds = assessments
                .Where(x => x.QuestionId == question.Id)
                .Select(x => x.KnowledgeConceptId)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            result.Questions.Add(new TeacherQuestionAnalyticsDto
            {
                QuestionId = question.Id,
                TestId = question.TestId,
                Text = question.Text,

                ParticipantsCount = participants.Length,
                CorrectCount = correctCount,
                IncorrectCount = participants.Length - correctCount,
                UnansweredCount = participants.Length - answeredCount,

                ErrorPercent = participants.Length > 0
                    ? Round(
                        100m * (participants.Length - correctCount)
                        / participants.Length)
                    : null,

                HistoricalConceptIds = historicalConceptIds,

                CurrentConceptIds = question.KnowledgeConceptLinks
                    .Where(x =>
                        x.IsConfirmed &&
                        activeConceptIds.Contains(x.KnowledgeConceptId))
                    .Select(x => x.KnowledgeConceptId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList(),

                WrongOptions = wrongOptions
            });
        }

        foreach (var concept in conceptRows)
        {
            var observations = assessments
                .Where(x => x.KnowledgeConceptId == concept.Id)
                .ToArray();

            var studentCalculations = observations
                 .GroupBy(x =>
                     attemptsById[x.TestAttemptId].UserId)
                 .Select(group =>
                     ConceptMasteryCalculator.Calculate(group))
                 .Where(x => x.Percent.HasValue)
                 .ToArray();

            var studentResults = studentCalculations
                .Select(x => x.Percent!.Value)
                .ToArray();

            var questionsCount = observations
                .Select(x => x.QuestionId)
                .Distinct()
                .Count();

            result.Concepts.Add(new TeacherConceptAnalyticsDto
            {
                ConceptId = concept.Id,
                Name = concept.Name,

                StudentsAssessed = studentResults.Length,
                QuestionsCount = questionsCount,

                AverageMasteryPercent = studentResults.Length > 0
                    ? Round(studentResults.Average())
                    : null,

                DataStatus = studentCalculations.Length == 0
                    ? "NoData"
                    : studentCalculations.All(x =>
                        x.DataStatus == "Sufficient")
                            ? "Sufficient"
                            : "Limited"
            });
        }

        DetectProblematicQuestions(
            result,
            assessments,
            attemptsById,
            conceptRows.ToDictionary(x => x.Id, x => x.Name));

        var questionableQuestionIds = result.Questions
            .Where(x => x.NeedsReview)
            .Select(x => x.QuestionId)
            .ToHashSet();

        DetectGroupAndIndividualDifficulties(
            result,
            assessments,
            attemptsById,
            questionableQuestionIds);

        var topics = await _topicRepository.Query()
            .AsNoTracking()
            .Where(x =>
                x.CourseKnowledgeGraphId == graph.Id &&
                x.IsActive &&
                x.LastSeenRevision == graph.Revision)
            .OrderBy(x => x.Order)
            .Select(x => new { x.Id, x.Name })
            .ToListAsync(cancellationToken);

        result.HasCurrentTopics = topics.Count > 0;

        var topicIds = topics.Select(x => x.Id).ToArray();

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

        var conceptResultsById = result.Concepts
            .ToDictionary(x => x.ConceptId);

        foreach (var topic in topics)
        {
            var ids = topicLinks
                .Where(x => x.KnowledgeTopicId == topic.Id)
                .Select(x => x.KnowledgeConceptId)
                .Distinct()
                .ToArray();

            var members = ids
                .Where(conceptResultsById.ContainsKey)
                .Select(id => conceptResultsById[id])
                .ToArray();

            var assessed = members
                .Where(x => x.AverageMasteryPercent.HasValue)
                .ToArray();

            result.Topics.Add(new TeacherTopicAnalyticsDto
            {
                TopicId = topic.Id,
                Name = topic.Name,
                TotalConcepts = members.Length,
                AssessedConcepts = assessed.Length,
                ConceptIds = ids.ToList(),

                AverageMasteryPercent = assessed.Length > 0
                    ? Round(assessed.Average(x =>
                        x.AverageMasteryPercent!.Value))
                    : null,

                DataStatus = assessed.Length == 0
                    ? "NoData"
                    : assessed.Length == members.Length &&
                      members.All(x => x.DataStatus == "Sufficient")
                        ? "Sufficient"
                        : "Limited"
            });
        }

        foreach (var group in latestAttempts.GroupBy(x => x.UserId))
        {
            var student = group.First();

            var studentAssessments = assessments
                .Where(x =>
                    attemptsById[x.TestAttemptId].UserId == group.Key)
                .ToArray();

            var percentages = group
                .Where(x => x.Percentage.HasValue)
                .Select(x => x.Percentage!.Value)
                .ToArray();

            result.Students.Add(new TeacherStudentAnalyticsDto
            {
                UserId = group.Key,
                FirstName = student.FirstName ?? "",
                LastName = student.LastName ?? "",

                CompletedTests = group.Count(),

                AverageTestPercent = percentages.Length > 0
                    ? Round(percentages.Average())
                    : null,

                AssessedConcepts = studentAssessments
                    .Select(x => x.KnowledgeConceptId)
                    .Distinct()
                    .Count(),

                IndividualDifficultyCases = result.Findings
                    .Count(x =>
                        x.Kind == "IndividualDifficulty" &&
                        x.UserId == group.Key)
            });
        }

        result.Students = result.Students
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ToList();

        var enrolledCount = await _enrollmentRepository.Query()
            .AsNoTracking()
            .CountAsync(x => x.CourseId == courseId, cancellationToken);

        var percentagesAll = latestAttempts
            .Where(x => x.Percentage.HasValue)
            .Select(x => x.Percentage!.Value)
            .ToArray();

        result.Summary = new TeacherAnalyticsSummaryDto
        {
            EnrolledStudents = enrolledCount,

            StudentsWithCompletedTests = latestAttempts
                .Select(x => x.UserId)
                .Distinct()
                .Count(),

            CompletedAttempts = attempts.Count,
            LatestCompletedAttempts = latestAttempts.Length,

            ExcludedLatestAttempts = latestAttempts
                .Count(x => !x.HasSnapshot),

            AverageTestPercent = percentagesAll.Length > 0
                ? Round(percentagesAll.Average())
                : null,

            AssessedConcepts = result.Concepts
                .Count(x => x.StudentsAssessed > 0),

            GroupDifficultyCases = result.Findings
                .Count(x => x.Kind == "GroupDifficulty"),

            IndividualDifficultyCases = result.Findings
                .Count(x => x.Kind == "IndividualDifficulty"),

            QuestionsForReview = result.Questions
                .Count(x => x.NeedsReview)
        };

        if (result.Summary.ExcludedLatestAttempts > 0)
        {
            result.Warnings.Add(
                "Частина завершених спроб не має історичного " +
                "знімка понять. Вони враховані в загальних " +
                "результатах тестів, але не в аналітиці понять.");
        }

        if (assessments.Any(x =>
            x.GraphRevision != graph.Revision))
        {
            result.Warnings.Add(
                "Деякі результати отримано за попередньої " +
                "ревізії графа. Для поточної аналітики " +
                "використано лише активні поняття.");
        }

        if (!result.HasCurrentTopics)
        {
            result.Warnings.Add(
                "Навчальні теми для поточної ревізії графа " +
                "відсутні або потребують оновлення.");
        }

        return result;
    }

    private static void DetectProblematicQuestions(
        TeacherKnowledgeAnalyticsDto result,
        IReadOnlyCollection<TestAttemptConceptAssessment> assessments,
        IReadOnlyDictionary<int, AttemptRow> attemptsById,
        IReadOnlyDictionary<int, string> conceptNames)
    {
        foreach (var question in result.Questions)
        {
            if (question.ParticipantsCount < MinStudentsForGroupConclusions)
                continue;

            decimal? bestContrast = null;
            int? bestConceptId = null;

            foreach (var conceptId in question.HistoricalConceptIds)
            {
                var current = assessments
                    .Where(x =>
                        x.QuestionId == question.QuestionId &&
                        x.KnowledgeConceptId == conceptId)
                    .ToArray();

                if (current.Length < MinStudentsForGroupConclusions)
                    continue;

                var users = current
                    .Select(x =>
                        attemptsById[x.TestAttemptId].UserId)
                    .ToHashSet();

                var other = assessments
                    .Where(x =>
                        x.KnowledgeConceptId == conceptId &&
                        x.QuestionId != question.QuestionId &&
                        users.Contains(
                            attemptsById[x.TestAttemptId].UserId))
                    .ToArray();

                if (other.Select(x => x.QuestionId).Distinct().Count() < 2 ||
                    other.Select(x =>
                        attemptsById[x.TestAttemptId].UserId)
                        .Distinct().Count() < MinStudentsForGroupConclusions)
                {
                    continue;
                }

                var currentError = 100m *
                    current.Count(x => !x.IsCorrect) / current.Length;

                var otherError = 100m *
                    other.Count(x => !x.IsCorrect) / other.Length;

                var contrast = currentError - otherError;

                if (currentError >= 65m &&
                    otherError <= 40m &&
                    contrast >= 40m &&
                    (!bestContrast.HasValue ||
                     contrast > bestContrast.Value))
                {
                    bestContrast = contrast;
                    bestConceptId = conceptId;
                }
            }

            if (!bestContrast.HasValue || !bestConceptId.HasValue)
                continue;

            question.NeedsReview = true;
            question.ErrorContrastPercent = Round(bestContrast.Value);

            result.Findings.Add(new TeacherAnalyticsFindingDto
            {
                Kind = "QuestionReview",
                QuestionId = question.QuestionId,
                ConceptId = bestConceptId,

                Title = $"Перевірити питання №{question.QuestionId}",

                Explanation =
                    $"Частка помилок на цьому питанні значно " +
                    $"перевищує результати інших питань про поняття " +
                    $"«{conceptNames[bestConceptId.Value]}». " +
                    $"Різниця становить {Round(bestContrast.Value)} " +
                    "відсоткових пунктів.",

                RecommendedAction =
                    "Перевірити формулювання питання, варіанти " +
                    "відповідей, правильність ключа та складність."
            });
        }
    }

    private static void DetectGroupAndIndividualDifficulties(
        TeacherKnowledgeAnalyticsDto result,
        IReadOnlyCollection<TestAttemptConceptAssessment> assessments,
        IReadOnlyDictionary<int, AttemptRow> attemptsById,
        IReadOnlySet<int> questionableQuestionIds)
    {
        var reliableAssessments = assessments
            .Where(x => !questionableQuestionIds.Contains(x.QuestionId))
            .ToArray();

        foreach (var concept in result.Concepts)
        {
            var observations = reliableAssessments
                .Where(x => x.KnowledgeConceptId == concept.ConceptId)
                .ToArray();

            if (observations.Length == 0)
                continue;

            var studentResults = observations
                .GroupBy(x =>
                    attemptsById[x.TestAttemptId].UserId)
                .Select(group => new
                {
                    UserId = group.Key,
                    Result = ConceptMasteryCalculator.Calculate(group)
                })
                .Where(x => x.Result.Percent.HasValue)
                .ToArray();

            var distinctQuestions = observations
                .Select(x => x.QuestionId)
                .Distinct()
                .Count();

            var sufficientlyDifficultQuestions = observations
                .GroupBy(x => x.QuestionId)
                .Count(group =>
                    group.Select(x =>
                        attemptsById[x.TestAttemptId].UserId)
                        .Distinct().Count() >= MinStudentsForGroupConclusions &&
                    100m * group.Count(x => !x.IsCorrect)
                        / group.Count() >= 60m);

            if (studentResults.Length >= MinStudentsForGroupConclusions &&
                distinctQuestions >= MinQuestions)
            {
                var average = studentResults.Average(x =>
                    x.Result.Percent!.Value);

                if (average < 60m &&
                    sufficientlyDifficultQuestions >= 2)
                {
                    concept.HasGroupDifficulty = true;

                    result.Findings.Add(new TeacherAnalyticsFindingDto
                    {
                        Kind = "GroupDifficulty",
                        ConceptId = concept.ConceptId,

                        Title = $"Групові труднощі: {concept.Name}",

                        Explanation =
                            "Значна частина групи має низькі результати " +
                            "за кількома різними питаннями, " +
                            $"пов'язаними з поняттям «{concept.Name}».",

                        RecommendedAction =
                            "Переглянути пояснення цього поняття, " +
                            "додати приклади або провести " +
                            "додаткове обговорення."
                    });
                }
            }

            foreach (var student in studentResults)
            {
                if (!student.Result.Percent.HasValue ||
                    student.Result.Percent.Value >= 60m)
                {
                    continue;
                }

                var otherStudents = studentResults
                    .Where(x =>
                        x.UserId != student.UserId &&
                        x.Result.QuestionsCount >= MinQuestions)
                    .ToArray();

                var hasEnoughQuestions =
                    student.Result.QuestionsCount >= MinQuestions;

                var hasGroupComparison =
                    hasEnoughQuestions &&
                    otherStudents.Length >= MinStudentsForGroupConclusions;

                if (hasGroupComparison)
                {
                    var otherAverage = otherStudents.Average(x =>
                        x.Result.Percent!.Value);

                    var difference =
                        otherAverage - student.Result.Percent.Value;

                    if (otherAverage < 75m || difference < 25m)
                        continue;
                }

                result.Findings.Add(new TeacherAnalyticsFindingDto
                {
                    Kind = "IndividualDifficulty",
                    ConceptId = concept.ConceptId,
                    UserId = student.UserId,

                    Title = $"Індивідуальні труднощі: {concept.Name}",

                    Explanation = hasGroupComparison
                        ? "Результат студента за цим поняттям " +
                          "суттєво нижчий за середній результат " +
                          "інших студентів групи."
                        : "За виконаними питаннями студент має " +
                          $"результат {Round(student.Result.Percent.Value)}%. " +
                          "Рекомендується перевірити засвоєння " +
                          "поняття. Висновок попередній, оскільки " +
                          "даних для надійного порівняння недостатньо.",

                    RecommendedAction = hasGroupComparison
                        ? "Запропонувати індивідуальне повторення " +
                          "навчального матеріалу."
                        : "Запропонувати повторення матеріалу " +
                          "та додаткові перевірочні завдання.",
                    EvidenceLevel = hasGroupComparison
                        ? "Comparative"
                        : "Preliminary",
                });
            }

        }
    }

    private static decimal Round(decimal value)
    {
        return Math.Round(
            value, 1, MidpointRounding.AwayFromZero);
    }

    private sealed record AttemptRow(
        int Id,
        int TestId,
        int UserId,
        string? FirstName,
        string? LastName,
        DateTime? CompletedAt,
        decimal? Percentage,
        bool HasSnapshot);
}