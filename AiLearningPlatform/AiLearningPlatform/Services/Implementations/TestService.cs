using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Data;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using AiLearningPlatform.Models.DTOs.Tests;
using AiLearningPlatform.Services.Implementations.Helpers;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AiLearningPlatform.Services.Implementations
{
    public class TestService : ITestService
    {
        private readonly IRepository<Test> _testRepository;
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly IRepository<Question> _questionRepository;
        private readonly IRepository<AnswerOption> _optionRepository;
        private readonly IRepository<TestAttempt> _attemptRepository;
        private readonly ApplicationDbContext _context;
        private readonly IRepository<CourseMaterial> _materialRepository;
        public TestService(
            IRepository<Test> testRepository,
            IRepository<Course> courseRepository,
            IRepository<Enrollment> enrollmentRepository,
            IRepository<Question> questionRepository,
            IRepository<AnswerOption> optionRepository,
            IRepository<TestAttempt> attemptRepository,
            ApplicationDbContext context,
            IRepository<CourseMaterial> materialRepository)
        {
            _testRepository = testRepository;
            _courseRepository = courseRepository;
            _enrollmentRepository = enrollmentRepository;

            _questionRepository = questionRepository;
            _optionRepository = optionRepository;
            _attemptRepository = attemptRepository;

            _context = context;
            _materialRepository = materialRepository;
        }
        // збереження повної чернетки
        public async Task<TestDto> SaveDraftAsync(
            int testId,
            SaveFullTestDto dto,
            int currentUserId)
        {
            // 1. Перевіряємо всі нові дані до змін у БД
            ValidateFullTest(dto);

            //var newQuestions = BuildQuestions(dto.Questions);

            // 2. Починаємо транзакцію
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // 3. Отримуємо існуючий тест
            var test = await _testRepository
                .Query()
                .AsSplitQuery()
                .Include(x => x.Course)
                .Include(x => x.Questions)
                    .ThenInclude(q => q.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            // 4. Перевіряємо доступ
            EnsureOwner(test.Course, currentUserId);
            EnsureEditable(test);

            if (test.Course.IsArchived)
                throw new InvalidOperationException(
                    "Не можна змінювати тест архівованого курсу");

            // 5. Захищаємо вже створені спроби
            var hasAttempts = await _attemptRepository
                .Query()
                .AnyAsync(x => x.TestId == testId);

            if (hasAttempts)
                throw new InvalidOperationException(
                    "Не можна змінювати тест, " +
                    "для якого вже існують спроби проходження");


            // Перевіряємо всі джерела питань
            var sourceMaterials = await LoadSourceMaterialsAsync(
                test.CourseId,
                dto.Questions);

            // Формуємо новий список з урахуванням
            // метаданих AI-генерації
            var newQuestions = BuildQuestions(
                dto.Questions,
                sourceMaterials);


            // 6. Оновлюємо налаштування
            test.Title = dto.Title.Trim();
            test.Description = dto.Description?.Trim();

            test.MaxAttempts = dto.MaxAttempts;
            test.Deadline = dto.Deadline;

            test.UpdatedAt = DateTime.UtcNow;

            // 7. Видаляємо старі варіанти та питання
            foreach (var oldQuestion in test.Questions.ToList())
            {
                foreach (var oldOption in oldQuestion.AnswerOptions.ToList())
                {
                    _optionRepository.Delete(oldOption);
                }

                _questionRepository.Delete(oldQuestion);
            }

            // 8. Додаємо повний новий список питань
            foreach (var newQuestion in newQuestions)
            {
                newQuestion.TestId = test.Id;

                await _questionRepository.AddAsync(newQuestion);
            }

            // 9. Зберігаємо всі зміни атомарно
            await _testRepository.SaveAsync();

            await transaction.CommitAsync();

            // 10. Отримуємо актуальний тест з БД
            return await GetByIdAsync(testId, currentUserId);
        }
        // створення тесту повне
        public async Task<TestDto> CreateFullAsync(
            int courseId,
            SaveFullTestDto dto,
            int currentUserId)
        {
            // 1. Перевіряємо курс і права власника
            var course = await GetCourseAsync(courseId);

            EnsureOwner(course, currentUserId);

            // 2. Валідуємо налаштування
            ValidateFullTest(dto);


            // 3. Перевіряємо джерела в межах цього курсу
            var sourceMaterials = await LoadSourceMaterialsAsync(
                courseId,
                dto.Questions);

            // 4. Формуємо та валідуємо питання
            var questions = BuildQuestions(
                dto.Questions,
                sourceMaterials);


            // 5. Створюємо тест у пам'яті
            var test = new Test
            {
                CourseId = courseId,

                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),

                MaxAttempts = dto.MaxAttempts,
                Deadline = dto.Deadline,

                IsPublished = false,
                IsArchived = false,

                CreatedAt = DateTime.UtcNow,

                Questions = questions
            };

            // 6. Зберігаємо весь граф сутностей
            // в одній транзакції
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await _testRepository.AddAsync(test);

            await _testRepository.SaveAsync();

            await transaction.CommitAsync();

            // 7. Повертаємо створений тест
            return MapToDto(test);
        }

        // Archive
        public async Task ArchiveAsync(
            int testId,
            int currentUserId)
        {
            var test = await _testRepository
                .Query()
                .Include(x => x.Course)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            EnsureOwner(test.Course, currentUserId);

            if (test.IsArchived)
                throw new InvalidOperationException(
                    "Тест уже архівований");

            test.IsArchived = true;
            test.UpdatedAt = DateTime.UtcNow;

            await _testRepository.SaveAsync();
        }

        // Publish
        public async Task PublishAsync(
            int testId,
            int currentUserId)
        {
            var test = await _testRepository
                .Query()
                .Include(x => x.Course)
                .Include(x => x.Questions)
                    .ThenInclude(x => x.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            EnsureOwner(test.Course, currentUserId);
            EnsureEditable(test);

            if (test.Course.IsArchived)
                throw new InvalidOperationException(
                    "Не можна публікувати тест архівованого курсу");

            ValidateDeadline(test.Deadline);

            if (!test.Questions.Any())
                throw new InvalidOperationException(
                    "Неможливо опублікувати тест без питань");

            foreach (var question in test.Questions)
            {
                TestQuestionValidator.Validate(
                    question.Text,
                    question.Type,
                    question.Points,
                    question.AnswerOptions.ToList());
            }

            test.IsPublished = true;
            test.UpdatedAt = DateTime.UtcNow;

            await _testRepository.SaveAsync();
        }

        //Delete
        public async Task DeleteAsync(
            int testId,
            int currentUserId)
        {
            var test = await _testRepository
                .Query()
                .Include(x => x.Course)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            EnsureOwner(test.Course, currentUserId);
            EnsureEditable(test);

            var hasAttempts = await _testRepository
                .Query()
                .AnyAsync(x =>
                    x.Id == testId &&
                    x.Attempts.Any());

            if (hasAttempts)
                throw new InvalidOperationException(
                    "Не можна видалити тест, який має спроби проходження");

            _testRepository.Delete(test);

            await _testRepository.SaveAsync();
        }

        //Update
        public async Task<TestDto> UpdateAsync(
            int testId,
            UpdateTestDto dto,
            int currentUserId)
        {
            var test = await _testRepository
                .Query()
                .Include(x => x.Course)
                .Include(x => x.Questions)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            EnsureOwner(test.Course, currentUserId);
            EnsureEditable(test);

            if (test.Course.IsArchived)
                throw new InvalidOperationException(
                    "Не можна редагувати тест архівованого курсу");

            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new InvalidOperationException(
                    "Назва тесту є обов'язковою");

            ValidateDeadline(dto.Deadline);

            test.Title = dto.Title.Trim();
            test.Description = dto.Description?.Trim();

            test.MaxAttempts = dto.MaxAttempts;
            test.Deadline = dto.Deadline;

            test.UpdatedAt = DateTime.UtcNow;

            await _testRepository.SaveAsync();

            return MapToDto(test);
        }

        // Get By Id
        public async Task<TestDto> GetByIdAsync(
            int testId,
            int currentUserId)
        {
            var test = await _testRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Course)
                .Include(x => x.Questions)
                .FirstOrDefaultAsync(x => x.Id == testId);

            if (test == null || test.Course.IsArchived)
                throw new KeyNotFoundException(
                    "Тест не знайдено");

            var isOwner =
                test.Course.CreatedByUserId == currentUserId;

            if (!isOwner)
            {
                if (!test.IsPublished || test.IsArchived)
                    throw new KeyNotFoundException(
                        "Тест не знайдено");

                var isEnrolled = await _enrollmentRepository
                    .Query()
                    .AnyAsync(x =>
                        x.CourseId == test.CourseId &&
                        x.UserId == currentUserId);

                if (!isEnrolled)
                    throw new ForbiddenException(
                        "Ви не маєте доступу до цього тесту");
            }

            return MapToDto(test);
        }
        // Get By Course
        public async Task<List<TestDto>> GetByCourseAsync(
             int courseId,
             int currentUserId)
        {
            var course = await GetCourseAsync(courseId);

            var isOwner =
                course.CreatedByUserId == currentUserId;

            if (!isOwner)
            {
                var isEnrolled = await _enrollmentRepository
                    .Query()
                    .AnyAsync(x =>
                        x.CourseId == courseId &&
                        x.UserId == currentUserId);

                if (!isEnrolled)
                    throw new ForbiddenException(
                        "Ви не є учасником цього курсу");
            }

            var query = _testRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.Questions)
                .Where(x => x.CourseId == courseId);

            if (!isOwner)
            {
                query = query.Where(x =>
                    x.IsPublished &&
                    !x.IsArchived);
            }

            var tests = await query
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            var result = tests
                .Select(MapToDto)
                .ToList();

            // Викладач отримує звичайний список тестів.
            // Персональний прогрес йому не потрібен.
            if (isOwner || tests.Count == 0)
                return result;

            // Отримуємо ID лише доступних студенту тестів.
            var testIds = tests
                .Select(x => x.Id)
                .ToList();

            // Один запит за всіма спробами студента
            // для тестів цього курсу.
            var attempts = await _attemptRepository
                .Query()
                .AsNoTracking()
                .Where(x =>
                    x.UserId == currentUserId &&
                    testIds.Contains(x.TestId))
                .Select(x => new
                {
                    x.Id,
                    x.TestId,
                    x.Status,
                    x.Score,
                    x.MaxScore,
                    x.Percentage,
                    x.StartedAt,
                    x.CompletedAt
                })
                .ToListAsync();

            // Групуємо спроби за тестами.
            var attemptsByTest = attempts
                .ToLookup(x => x.TestId);

            var now = DateTime.UtcNow;

            foreach (var testDto in result)
            {
                var testAttempts = attemptsByTest[testDto.Id]
                    .ToList();

                var completedAttempts = testAttempts
                    .Where(x =>
                        x.Status == TestAttemptStatus.Completed)
                    .ToList();

                var activeAttempt = testAttempts
                    .Where(x =>
                        x.Status == TestAttemptStatus.InProgress)
                    .OrderByDescending(x => x.StartedAt)
                    .FirstOrDefault();

                var bestAttempt = completedAttempts
                    .Where(x => x.Percentage.HasValue)
                    .OrderByDescending(x => x.Percentage)
                    .ThenByDescending(x => x.CompletedAt)
                    .FirstOrDefault();

                var lastCompletedAt = completedAttempts
                    .Where(x => x.CompletedAt.HasValue)
                    .OrderByDescending(x => x.CompletedAt)
                    .Select(x => x.CompletedAt)
                    .FirstOrDefault();

                var isDeadlinePassed =
                    testDto.Deadline.HasValue &&
                    testDto.Deadline.Value <= now;

                var attemptsCount = testAttempts.Count;

                int? remainingAttempts = testDto.MaxAttempts.HasValue
                    ? Math.Max(
                        0,
                        testDto.MaxAttempts.Value - attemptsCount)
                    : null;

                var hasRemainingAttempts =
                    !remainingAttempts.HasValue ||
                    remainingAttempts.Value > 0;

                var canContinueAttempt =
                    activeAttempt != null;

                var canStartNewAttempt =
                    !canContinueAttempt &&
                    !isDeadlinePassed &&
                    hasRemainingAttempts;

                StudentTestStatus status;

                if (canContinueAttempt)
                {
                    status = StudentTestStatus.InProgress;
                }
                else if (completedAttempts.Count > 0)
                {
                    status = StudentTestStatus.Completed;
                }
                else if (isDeadlinePassed)
                {
                    status = StudentTestStatus.Expired;
                }
                else if (!hasRemainingAttempts)
                {
                    status = StudentTestStatus.AttemptsExhausted;
                }
                else
                {
                    status = StudentTestStatus.NotStarted;
                }

                testDto.StudentProgress = new StudentTestProgressDto
                {
                    Status = status,

                    AttemptsCount = attemptsCount,

                    CompletedAttemptsCount =
                        completedAttempts.Count,

                    RemainingAttempts = remainingAttempts,

                    ActiveAttemptId = activeAttempt?.Id,

                    BestScore = bestAttempt?.Score,

                    BestMaxScore = bestAttempt?.MaxScore,

                    BestPercentage = bestAttempt?.Percentage,

                    LastCompletedAt = lastCompletedAt,

                    IsDeadlinePassed = isDeadlinePassed,

                    CanStartNewAttempt = canStartNewAttempt,

                    CanContinueAttempt = canContinueAttempt
                };
            }

            return result;
        }
        // CREATE
        public async Task<TestDto> CreateAsync(
            int courseId,
            CreateTestDto dto,
            int currentUserId)
        {
            var course = await GetCourseAsync(courseId);

            EnsureOwner(course, currentUserId);

            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new InvalidOperationException(
                    "Назва тесту є обов'язковою");

            ValidateDeadline(dto.Deadline);

            var test = new Test
            {
                CourseId = courseId,

                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),

                MaxAttempts = dto.MaxAttempts,
                Deadline = dto.Deadline,

                IsPublished = false,
                IsArchived = false,

                CreatedAt = DateTime.UtcNow
            };

            await _testRepository.AddAsync(test);
            await _testRepository.SaveAsync();

            return MapToDto(test);
        }
        // PRIVATE HELPERS
        private async Task<Course> GetCourseAsync(int courseId)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x =>
                    x.Id == courseId &&
                    !x.IsArchived);

            if (course == null)
                throw new KeyNotFoundException(
                    "Курс не знайдено");

            return course;
        }

        private static void EnsureOwner(
            Course course,
            int currentUserId)
        {
            if (course.CreatedByUserId != currentUserId)
                throw new ForbiddenException(
                    "Лише власник курсу може керувати тестами");
        }

        private static void EnsureEditable(Test test)
        {
            if (test.IsArchived)
                throw new InvalidOperationException(
                    "Архівований тест не можна редагувати");

            if (test.IsPublished)
                throw new InvalidOperationException(
                    "Опублікований тест не можна редагувати");
        }

        private static void ValidateDeadline(DateTime? deadline)
        {
            if (!deadline.HasValue)
                return;

            if (deadline.Value.Kind != DateTimeKind.Utc)
                throw new InvalidOperationException(
                    "Deadline потрібно передавати в UTC");

            if (deadline.Value <= DateTime.UtcNow)
                throw new InvalidOperationException(
                    "Дедлайн тесту повинен бути в майбутньому");
        }

        private static TestDto MapToDto(Test test)
        {
            return new TestDto
            {
                Id = test.Id,
                CourseId = test.CourseId,
                Title = test.Title,
                Description = test.Description,

                IsPublished = test.IsPublished,
                IsArchived = test.IsArchived,

                MaxAttempts = test.MaxAttempts,
                Deadline = test.Deadline,

                QuestionsCount = test.Questions.Count,
                TotalPoints = test.Questions.Sum(x => x.Points),

                CreatedAt = test.CreatedAt,
                UpdatedAt = test.UpdatedAt
            };
        }
        // перевірка джерел курсу

        private async Task<Dictionary<int, CourseMaterial>>
            LoadSourceMaterialsAsync(
                int courseId,
                List<CreateQuestionDto> questions)
        {


            if (questions == null)
            {
                throw new InvalidOperationException(
                    "Список питань не може бути null.");
            }


            var sourceIds = questions
                .Where(q => q != null &&
                            q.SourceMaterialId.HasValue)
                .Select(q => q.SourceMaterialId!.Value)
                .Distinct()
                .ToList();

            if (sourceIds.Count == 0)
                return new Dictionary<int, CourseMaterial>();

            var materials = await _materialRepository
                .Query()
                .AsNoTracking()
                .Where(x =>
                    x.CourseId == courseId &&
                    sourceIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id);

            if (materials.Count != sourceIds.Count)
            {
                throw new InvalidOperationException(
                    "Одне або декілька джерел запитань " +
                    "не належать цьому курсу або були видалені.");
            }

            return materials;
        }



        private static List<Question> BuildQuestions(
            List<CreateQuestionDto>? questions,
            IReadOnlyDictionary<int, CourseMaterial> sourceMaterials)
        {
            if (questions == null)
            {
                throw new InvalidOperationException(
                    "Список питань не може бути null");
            }

            var result = new List<Question>();

            for (var i = 0; i < questions.Count; i++)
            {
                var dto = questions[i];

                if (dto == null)
                {
                    throw new InvalidOperationException(
                        $"Питання №{i + 1} не може бути порожнім");
                }

                if (dto.AnswerOptions == null ||
                    dto.AnswerOptions.Any(x => x == null))
                {
                    throw new InvalidOperationException(
                        $"Питання №{i + 1} містить некоректні відповіді");
                }

                var options = dto.AnswerOptions
                    .Select((option, index) => new AnswerOption
                    {
                        Text = option.Text?.Trim() ?? string.Empty,
                        IsCorrect = option.IsCorrect,
                        Order = index + 1
                    })
                    .ToList();

                try
                {
                    TestQuestionValidator.Validate(
                        dto.Text,
                        dto.Type,
                        dto.Points,
                        options);
                }
                catch (InvalidOperationException ex)
                {
                    throw new InvalidOperationException(
                        $"Питання №{i + 1}: {ex.Message}");
                }

                // Перевіряємо й готуємо джерело
                var source = QuestionSourceHelper.Validate(
                    dto,
                    sourceMaterials,
                    i + 1);

                result.Add(new Question
                {
                    Text = dto.Text.Trim(),
                    Type = dto.Type,
                    Points = dto.Points,
                    Order = i + 1,

                    AnswerOptions = options,

                    IsAiGenerated = dto.IsAiGenerated,

                    SourceMaterialId = source.MaterialId,
                    SourceMaterialTitle = source.Title,
                    SourceChunkIndex = source.ChunkIndex,
                    SourceExcerpt = source.Excerpt
                });
            }

            return result;
        }

    
        private static void ValidateFullTest(
            SaveFullTestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new InvalidOperationException(
                    "Назва тесту є обов'язковою");

            var title = dto.Title.Trim();

            if (title.Length < 3 || title.Length > 200)
                throw new InvalidOperationException(
                    "Назва тесту повинна містити від 3 до 200 символів");

            if (dto.Description?.Trim().Length > 2000)
                throw new InvalidOperationException(
                    "Опис тесту не може перевищувати 2000 символів");

            if (dto.MaxAttempts.HasValue &&
                dto.MaxAttempts.Value <= 0)
            {
                throw new InvalidOperationException(
                    "Кількість спроб повинна бути більшою за нуль");
            }

            ValidateDeadline(dto.Deadline);
        }


    }
}