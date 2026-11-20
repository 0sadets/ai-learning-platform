using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.TestAttempts;
using AiLearningPlatform.Models.DTOs.TestResults;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AiLearningPlatform.Services.Implementations
{
    public class TestAttemptService : ITestAttemptService
    {
        private readonly IRepository<Test> _testRepository;
        private readonly IRepository<TestAttempt> _attemptRepository;
        private readonly IRepository<StudentAnswer> _studentAnswerRepository;
        private readonly IRepository<Question> _questionRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly ApplicationDbContext _context;

        public TestAttemptService(
            IRepository<Test> testRepository,
            IRepository<TestAttempt> attemptRepository,
            IRepository<StudentAnswer> studentAnswerRepository,
            IRepository<Enrollment> enrollmentRepository,
            ApplicationDbContext context,
            IRepository<Question> questionRepository)
        {
            _testRepository = testRepository;
            _attemptRepository = attemptRepository;
            _studentAnswerRepository = studentAnswerRepository;
            _enrollmentRepository = enrollmentRepository;
            _context = context;
            _questionRepository = questionRepository;
        }
        // деталі спроби студента
        public async Task<TeacherAttemptDetailsDto>
            GetAttemptDetailsForTeacherAsync(
                int attemptId,
                int currentUserId)
        {
            var attemptInfo = await _attemptRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.Id == attemptId)
                .Select(x => new
                {
                    x.TestId,
                    x.Status
                })
                .FirstOrDefaultAsync();

            if (attemptInfo == null)
                throw new KeyNotFoundException(
                    "Спробу не знайдено");

            await GetOwnedTestAsync(
                attemptInfo.TestId,
                currentUserId);

            if (attemptInfo.Status != TestAttemptStatus.Completed)
                throw new InvalidOperationException(
                    "Спроба ще не завершена");

            var attempt = await _attemptRepository
                .Query()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.User)
                .Include(x => x.Answers)
                    .ThenInclude(x => x.SelectedOptions)
                .Include(x => x.Test)
                    .ThenInclude(x => x.Questions)
                        .ThenInclude(x => x.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Спробу не знайдено");

            var answersByQuestion = attempt.Answers
                .ToDictionary(x => x.QuestionId);

            var questions = attempt.Test.Questions
                .OrderBy(x => x.Order)
                .Select(question =>
                {
                    answersByQuestion.TryGetValue(
                        question.Id,
                        out var studentAnswer);

                    var selectedOptionIds =
                        studentAnswer?.SelectedOptions
                            .Select(x => x.AnswerOptionId)
                            .ToHashSet()
                        ?? new HashSet<int>();

                    var isCorrect =
                        studentAnswer?.IsCorrect == true;

                    return new TeacherQuestionResultDto
                    {
                        QuestionId = question.Id,

                        Text = question.Text,
                        Type = question.Type,

                        Order = question.Order,

                        Points = question.Points,

                        EarnedPoints = isCorrect
                            ? question.Points
                            : 0,

                        WasAnswered = selectedOptionIds.Count > 0,

                        IsCorrect = isCorrect,

                        AnswerOptions = question.AnswerOptions
                            .OrderBy(x => x.Order)
                            .Select(option =>
                                new TeacherAnswerOptionResultDto
                                {
                                    Id = option.Id,
                                    Text = option.Text,
                                    Order = option.Order,

                                    IsCorrect = option.IsCorrect,

                                    IsSelected = selectedOptionIds
                                        .Contains(option.Id)
                                })
                            .ToList()
                    };
                })
                .ToList();

            return new TeacherAttemptDetailsDto
            {
                AttemptId = attempt.Id,
                TestId = attempt.TestId,

                TestTitle = attempt.Test.Title,

                UserId = attempt.UserId,

                FirstName = attempt.User.FirstName,
                LastName = attempt.User.LastName,
                Email = attempt.User.Email ?? "",

                Status = attempt.Status,

                StartedAt = attempt.StartedAt,
                CompletedAt = attempt.CompletedAt,

                Score = attempt.Score,
                MaxScore = attempt.MaxScore,
                Percentage = attempt.Percentage,

                Questions = questions
            };
        }
        // усі результати тесту
        public async Task<TeacherTestResultsDto>
        GetTestResultsForTeacherAsync(
            int testId,
            int currentUserId)
        {
            var test = await GetOwnedTestAsync(
                testId,
                currentUserId);

            var attempts = await _attemptRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.TestId == testId)
                .OrderByDescending(x => x.StartedAt)
                .Select(x => new
                {
                    x.Id,
                    x.UserId,

                    FirstName = x.User.FirstName,
                    LastName = x.User.LastName,
                    Email = x.User.Email,

                    x.Status,
                    x.StartedAt,
                    x.CompletedAt,

                    x.Score,
                    x.MaxScore,
                    x.Percentage
                })
                .ToListAsync();

            var students = attempts
                .GroupBy(x => x.UserId)
                .Select(group =>
                {
                    var bestAttempt = group
                        .Where(x =>
                            x.Status == TestAttemptStatus.Completed &&
                            x.Percentage.HasValue)
                        .OrderByDescending(x => x.Percentage)
                        .ThenByDescending(x => x.CompletedAt)
                        .FirstOrDefault();

                    var lastCompletedAt = group
                        .Where(x =>
                            x.Status == TestAttemptStatus.Completed)
                        .OrderByDescending(x => x.CompletedAt)
                        .Select(x => x.CompletedAt)
                        .FirstOrDefault();

                    var user = group.First();

                    return new TeacherStudentResultDto
                    {
                        UserId = group.Key,

                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        Email = user.Email ?? "",

                        AttemptsCount = group.Count(),

                        BestScore = bestAttempt?.Score,
                        BestMaxScore = bestAttempt?.MaxScore,
                        BestPercentage = bestAttempt?.Percentage,

                        LastCompletedAt = lastCompletedAt,

                        Attempts = group
                            .OrderByDescending(x => x.StartedAt)
                            .Select(x => new TeacherAttemptSummaryDto
                            {
                                AttemptId = x.Id,

                                Status = x.Status,

                                StartedAt = x.StartedAt,
                                CompletedAt = x.CompletedAt,

                                Score = x.Score,
                                MaxScore = x.MaxScore,
                                Percentage = x.Percentage
                            })
                            .ToList()
                    };
                })
                .OrderBy(x => x.LastName)
                .ThenBy(x => x.FirstName)
                .ToList();

            return new TeacherTestResultsDto
            {
                TestId = test.Id,
                TestTitle = test.Title,

                StudentsCount = students.Count,

                TotalAttempts = attempts.Count,

                CompletedAttempts = attempts.Count(x =>
                    x.Status == TestAttemptStatus.Completed),

                InProgressAttempts = attempts.Count(x =>
                    x.Status == TestAttemptStatus.InProgress),

                Students = students
            };
        }


        public async Task<TestAttemptResultDto> GetResultAsync(
           int attemptId,
           int currentUserId)
        {
            var attempt = await _attemptRepository
                .Query()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Спробу не знайдено");

            if (attempt.UserId != currentUserId)
                throw new ForbiddenException(
                    "Ви не маєте доступу до цієї спроби");

            if (attempt.Status != TestAttemptStatus.Completed)
                throw new InvalidOperationException(
                    "Спроба ще не завершена");

            // Завантажуємо всі питання тесту разом із варіантами
            var questions = await _questionRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.TestId == attempt.TestId)
                .Include(x => x.AnswerOptions)
                .OrderBy(x => x.Order)
                .ToListAsync();

            // Завантажуємо відповіді студента
            var studentAnswers = await _studentAnswerRepository
                .Query()
                .AsNoTracking()
                .Where(x => x.TestAttemptId == attemptId)
                .Include(x => x.SelectedOptions)
                .ToListAsync();

            var answersByQuestionId = studentAnswers
                .ToDictionary(x => x.QuestionId);

            var questionResults = questions.Select(question =>
            {
                answersByQuestionId.TryGetValue(
                    question.Id,
                    out var studentAnswer);

                var selectedOptionIds = studentAnswer?.SelectedOptions
                    .Select(x => x.AnswerOptionId)
                    .ToHashSet() ?? new HashSet<int>();

                return new AttemptQuestionResultDto
                {
                    QuestionId = question.Id,

                    Text = question.Text,
                    Type = question.Type,
                    Points = question.Points,
                    Order = question.Order,

                    IsAnswered = studentAnswer != null,

                    IsCorrect = studentAnswer?.IsCorrect,

                    TextAnswer = studentAnswer?.TextAnswer,

                    AnswerOptions = question.AnswerOptions
                        .OrderBy(x => x.Order)
                        .Select(option => new AttemptAnswerOptionDto
                        {
                            Id = option.Id,
                            Text = option.Text,
                            Order = option.Order,

                            IsCorrect = option.IsCorrect,

                            IsSelected = selectedOptionIds.Contains(option.Id)
                        })
                        .ToList(),

                    IsAiGenerated = question.IsAiGenerated,

                    SourceMaterialId = question.IsAiGenerated
                        ? question.SourceMaterialId
                        : null,

                    SourceMaterialTitle = question.IsAiGenerated
                        ? question.SourceMaterialTitle
                        : null,

                    SourceChunkIndex = question.IsAiGenerated
                        ? question.SourceChunkIndex
                        : null,

                    SourceExcerpt = question.IsAiGenerated
                        ? question.SourceExcerpt
                        : null
                };
            }).ToList();

            return new TestAttemptResultDto
            {
                Id = attempt.Id,
                TestId = attempt.TestId,

                Status = attempt.Status,

                StartedAt = attempt.StartedAt,
                CompletedAt = attempt.CompletedAt,

                Score = attempt.Score,
                MaxScore = attempt.MaxScore,
                Percentage = attempt.Percentage,

                Questions = questionResults
            };
        }
        //історія спроб студента
        public async Task<List<TestAttemptResultDto>> GetMyAttemptsAsync(
            int testId,
            int currentUserId)
        {
            var testExists = await _testRepository
                .Query()
                .AnyAsync(x => x.Id == testId);

            if (!testExists)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            var attempts = await _attemptRepository
                .Query()
                .AsNoTracking()
                .Where(x =>
                    x.TestId == testId &&
                    x.UserId == currentUserId)
                .OrderByDescending(x => x.StartedAt)
                .ToListAsync();

            return attempts
                .Select(MapToResult)
                .ToList();
        }
        //SUBMIT
        public async Task<TestAttemptResultDto> SubmitAsync(
            int attemptId,
            SubmitTestAttemptDto dto,
            int currentUserId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var attempt = await _attemptRepository
                .Query()
                .AsSplitQuery()
                .Include(x => x.Test)
                    .ThenInclude(t => t.Questions)
                        .ThenInclude(q => q.AnswerOptions)
                .Include(x => x.Test)
                    .ThenInclude(t => t.Questions)
                        .ThenInclude(q => q.KnowledgeConceptLinks)
                .FirstOrDefaultAsync(x => x.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Спробу не знайдено");

            if (attempt.UserId != currentUserId)
                throw new ForbiddenException(
                    "Ви не маєте доступу до цієї спроби");

            if (attempt.Status != TestAttemptStatus.InProgress)
                throw new InvalidOperationException(
                    "Ця спроба вже завершена");

            if (dto.Answers == null)
                throw new InvalidOperationException(
                    "Відповіді не передано");

            var questions = attempt.Test.Questions.ToList();

            if (questions.Count == 0)
                throw new InvalidOperationException(
                    "Тест не містить питань");

            if (dto.Answers.Any(x => x == null))
                throw new InvalidOperationException(
                    "Відповідь не може бути порожньою");

            var duplicateQuestionIds = dto.Answers
                .GroupBy(x => x.QuestionId)
                .Any(x => x.Count() > 1);

            if (duplicateQuestionIds)
                throw new InvalidOperationException(
                    "Одне питання не може мати кілька записів відповіді");

            var questionsById = questions.ToDictionary(x => x.Id);

            var score = 0;
            var maxScore = 0;

            var answerResults = new Dictionary<int, bool>();

            foreach (var question in questions)
            {
                maxScore = checked(maxScore + question.Points);
            }

            if (maxScore <= 0)
                throw new InvalidOperationException(
                    "Максимальна кількість балів тесту некоректна");

            foreach (var answerDto in dto.Answers)
            {
                if (!questionsById.TryGetValue(
                    answerDto.QuestionId,
                    out var question))
                {
                    throw new InvalidOperationException(
                        $"Питання {answerDto.QuestionId} не належить цьому тесту");
                }

                var selectedIds = answerDto.SelectedOptionIds;

                if (selectedIds == null)
                    throw new InvalidOperationException(
                        "Список вибраних варіантів не може бути null");

                if (selectedIds.Count != selectedIds.Distinct().Count())
                    throw new InvalidOperationException(
                        "Варіанти відповіді не повинні повторюватися");

                if (question.Type == QuestionType.Text)
                    throw new InvalidOperationException(
                        "Текстові питання поки не підтримуються");

                if (question.Type != QuestionType.SingleChoice &&
                    question.Type != QuestionType.MultipleChoice &&
                    question.Type != QuestionType.TrueFalse)
                {
                    throw new InvalidOperationException(
                        "Непідтримуваний тип питання");
                }

                if ((question.Type == QuestionType.SingleChoice ||
                     question.Type == QuestionType.TrueFalse) &&
                    selectedIds.Count > 1)
                {
                    throw new InvalidOperationException(
                        "Для цього типу питання можна вибрати " +
                        "лише одну відповідь");
                }

                var options = question.AnswerOptions.ToList();

                var validOptionIds = options
                    .Select(x => x.Id)
                    .ToHashSet();

                if (selectedIds.Any(x => !validOptionIds.Contains(x)))
                    throw new InvalidOperationException(
                        $"Вибрані варіанти не належать питанню {question.Id}");

                if (selectedIds.Count == 0)
                    continue;

                var correctOptionIds = options
                    .Where(x => x.IsCorrect)
                    .Select(x => x.Id)
                    .ToHashSet();

                var isCorrect = selectedIds
                    .ToHashSet()
                    .SetEquals(correctOptionIds);

                answerResults[question.Id] = isCorrect;

                if (isCorrect)
                    score = checked(score + question.Points);

                var studentAnswer = new StudentAnswer
                {
                    TestAttemptId = attempt.Id,
                    QuestionId = question.Id,
                    IsCorrect = isCorrect,

                    SelectedOptions = selectedIds
                        .Select(optionId => new StudentAnswerOption
                        {
                            AnswerOptionId = optionId
                        })
                        .ToList()
                };

                await _studentAnswerRepository.AddAsync(studentAnswer);
            }

            var percentage = Math.Round(
                score * 100m / maxScore,
                2,
                MidpointRounding.AwayFromZero);

            attempt.Score = score;
            attempt.MaxScore = maxScore;
            attempt.Percentage = percentage;

            attempt.CompletedAt = DateTime.UtcNow;
            attempt.Status = TestAttemptStatus.Completed;

            var graphRevision = await _context
                .Set<CourseKnowledgeGraph>()
                .AsNoTracking()
                .Where(x => x.CourseId == attempt.Test.CourseId)
                .Select(x => (int?)x.Revision)
                .FirstOrDefaultAsync();

            var assessments =
                new List<TestAttemptConceptAssessment>();

            foreach (var question in questions)
            {
                var conceptIds = question.KnowledgeConceptLinks
                    .Where(x => x.IsConfirmed)
                    .Select(x => x.KnowledgeConceptId)
                    .Distinct()
                    .ToArray();

                if (conceptIds.Length == 0)
                    continue;

                var isAnswered = answerResults.TryGetValue(
                    question.Id,
                    out var isCorrect);

                foreach (var conceptId in conceptIds)
                {
                    assessments.Add(new TestAttemptConceptAssessment
                    {
                        TestAttemptId = attempt.Id,
                        QuestionId = question.Id,
                        KnowledgeConceptId = conceptId,

                        QuestionPoints = question.Points,
                        LinkedConceptsCount = conceptIds.Length,

                        IsAnswered = isAnswered,
                        IsCorrect = isAnswered && isCorrect,

                        GraphRevision = graphRevision,
                        CreatedAtUtc = attempt.CompletedAt.Value
                    });
                }
            }

            _context.Set<TestAttemptConceptAssessment>()
                .AddRange(assessments);

            attempt.KnowledgeAssessmentsCaptured = true;

            await _attemptRepository.SaveAsync();

            await transaction.CommitAsync();

            return MapToResult(attempt);
        }

        // отримання активної спроби
        public async Task<TestAttemptDto> GetInProgressAsync(
            int attemptId,
            int currentUserId)
        {
            var attempt = await _attemptRepository
                .Query()
                .AsNoTracking()
                .AsSplitQuery()
                .Include(x => x.Test)
                    .ThenInclude(t => t.Questions)
                        .ThenInclude(q => q.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == attemptId);

            if (attempt == null)
                throw new KeyNotFoundException(
                    "Спробу не знайдено");

            if (attempt.UserId != currentUserId)
                throw new ForbiddenException(
                    "Ви не маєте доступу до цієї спроби");

            if (attempt.Status != TestAttemptStatus.InProgress)
                throw new InvalidOperationException(
                    "Ця спроба вже завершена");

            return MapToAttemptDto(attempt);
        }


        // START
        public async Task<TestAttemptDto> StartAsync(
            int testId,
            int currentUserId)
        {
            int attemptId;

            await using (var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable))
            {
                var test = await _testRepository
                    .Query()
                    .AsNoTracking()
                    .Include(x => x.Course)
                    .FirstOrDefaultAsync(x => x.Id == testId);

                if (test == null)
                    throw new KeyNotFoundException(
                        "Тест не знайдено");

                var isEnrolled = await _enrollmentRepository
                    .Query()
                    .AnyAsync(x =>
                        x.CourseId == test.CourseId &&
                        x.UserId == currentUserId);

                if (!isEnrolled)
                    throw new ForbiddenException(
                        "Ви не є учасником цього курсу");

                var activeAttempt = await _attemptRepository
                    .Query()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.TestId == testId &&
                        x.UserId == currentUserId &&
                        x.Status == TestAttemptStatus.InProgress);

                if (activeAttempt != null)
                {
                    attemptId = activeAttempt.Id;
                }
                else
                {
                    if (!test.IsPublished)
                        throw new InvalidOperationException(
                            "Тест ще не опублікований");

                    if (test.IsArchived || test.Course.IsArchived)
                        throw new InvalidOperationException(
                            "Тест недоступний для проходження");

                    if (test.Deadline.HasValue &&
                        test.Deadline.Value <= DateTime.UtcNow)
                    {
                        throw new InvalidOperationException(
                            "Дедлайн проходження тесту минув");
                    }

                    var attemptsCount = await _attemptRepository
                        .Query()
                        .CountAsync(x =>
                            x.TestId == testId &&
                            x.UserId == currentUserId);

                    if (test.MaxAttempts.HasValue &&
                        attemptsCount >= test.MaxAttempts.Value)
                    {
                        throw new InvalidOperationException(
                            "Ви використали всі доступні спроби");
                    }

                    var attempt = new TestAttempt
                    {
                        TestId = testId,
                        UserId = currentUserId,

                        StartedAt = DateTime.UtcNow,
                        Status = TestAttemptStatus.InProgress
                    };

                    await _attemptRepository.AddAsync(attempt);
                    await _attemptRepository.SaveAsync();

                    attemptId = attempt.Id;
                }

                await transaction.CommitAsync();
            }

            return await GetInProgressAsync(
                attemptId, currentUserId);
        }
        // private helpers
        private static TestAttemptResultDto MapToResult(
            TestAttempt attempt)
        {
            return new TestAttemptResultDto
            {
                Id = attempt.Id,
                TestId = attempt.TestId,

                Status = attempt.Status,

                StartedAt = attempt.StartedAt,
                CompletedAt = attempt.CompletedAt,

                Score = attempt.Score,
                MaxScore = attempt.MaxScore,
                Percentage = attempt.Percentage
            };
        }

        private static TestAttemptDto MapToAttemptDto(
            TestAttempt attempt)
        {
            return new TestAttemptDto
            {
                Id = attempt.Id,

                TestId = attempt.TestId,
                TestTitle = attempt.Test.Title,

                StartedAt = attempt.StartedAt,
                Status = attempt.Status,

                Questions = attempt.Test.Questions
                    .OrderBy(q => q.Order)
                    .Select(q => new StudentTestQuestionDto
                    {
                        Id = q.Id,
                        Text = q.Text,
                        Type = q.Type,

                        Order = q.Order,
                        Points = q.Points,

                        AnswerOptions = q.AnswerOptions
                            .OrderBy(o => o.Order)
                            .Select(o => new StudentTestOptionDto
                            {
                                Id = o.Id,
                                Text = o.Text,
                                Order = o.Order
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }
        private async Task<Test> GetOwnedTestAsync(
            int testId,
            int currentUserId)
        {
            var test = await _testRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Course)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            if (test.Course.CreatedByUserId != currentUserId)
                throw new ForbiddenException(
                    "Лише власник курсу може переглядати " +
                    "результати студентів");

            return test;
        }
    }
}