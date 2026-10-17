using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using AiLearningPlatform.Services.Implementations.Helpers;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations
{
    public class TestQuestionService : ITestQuestionService
    {
        private readonly IRepository<Test> _testRepository;
        private readonly IRepository<Question> _questionRepository;
        private readonly IRepository<AnswerOption> _optionRepository;
        private readonly IRepository<TestAttempt> _attemptRepository;

        public TestQuestionService(
            IRepository<Test> testRepository,
            IRepository<Question> questionRepository,
            IRepository<AnswerOption> optionRepository,
            IRepository<TestAttempt> attemptRepository)
        {
            _testRepository = testRepository;
            _questionRepository = questionRepository;
            _optionRepository = optionRepository;
            _attemptRepository = attemptRepository;
        }

        //REORDER 
        public async Task ReorderAsync(
            int testId,
            ReorderQuestionsDto dto,
            int currentUserId)
        {
            var test = await GetOwnedTestAsync(
                testId, currentUserId);

            EnsureEditable(test);
            await EnsureNoAttemptsAsync(testId);

            var questions = await _questionRepository
                .Query()
                .Where(x => x.TestId == testId)
                .ToListAsync();

            if (questions.Count == 0)
                throw new InvalidOperationException(
                    "У тесті немає питань");

            if (dto.QuestionIds == null ||
                dto.QuestionIds.Count != questions.Count)
            {
                throw new InvalidOperationException(
                    "Потрібно передати всі питання тесту");
            }

            var currentIds = questions
                .Select(x => x.Id)
                .OrderBy(x => x)
                .ToList();

            var requestedIds = dto.QuestionIds
                .OrderBy(x => x)
                .ToList();

            if (!currentIds.SequenceEqual(requestedIds))
                throw new InvalidOperationException(
                    "Список питань містить некоректні ID");

            var questionsById = questions.ToDictionary(x => x.Id);

            for (var i = 0; i < dto.QuestionIds.Count; i++)
            {
                var question = questionsById[dto.QuestionIds[i]];
                question.Order = i + 1;
            }

            await _questionRepository.SaveAsync();
        }
        // DELETE
        public async Task DeleteAsync(
            int questionId,
            int currentUserId)
        {
            var question = await _questionRepository
                .Query()
                .Include(x => x.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == questionId);

            if (question == null)
                throw new KeyNotFoundException(
                    "Питання не знайдено");

            var test = await GetOwnedTestAsync(
                question.TestId, currentUserId);

            EnsureEditable(test);
            await EnsureNoAttemptsAsync(test.Id);

            foreach (var option in question.AnswerOptions.ToList())
            {
                _optionRepository.Delete(option);
            }

            _questionRepository.Delete(question);

            var remainingQuestions = await _questionRepository
                .Query()
                .Where(x =>
                    x.TestId == test.Id &&
                    x.Id != questionId)
                .OrderBy(x => x.Order)
                .ThenBy(x => x.Id)
                .ToListAsync();

            for (var i = 0; i < remainingQuestions.Count; i++)
            {
                remainingQuestions[i].Order = i + 1;
            }

            await _questionRepository.SaveAsync();
        }

        //UPDATE
        public async Task<QuestionDto> UpdateAsync(
            int questionId,
            UpdateQuestionDto dto,
            int currentUserId)
        {
            var question = await _questionRepository
                .Query()
                .Include(x => x.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == questionId);

            if (question == null)
                throw new KeyNotFoundException(
                    "Питання не знайдено");

            var test = await GetOwnedTestAsync(
                question.TestId, currentUserId);

            EnsureEditable(test);
            await EnsureNoAttemptsAsync(test.Id);

            var newOptions = BuildOptions(dto.AnswerOptions);

            TestQuestionValidator.Validate(
                dto.Text,
                dto.Type,
                dto.Points,
                newOptions);

            question.Text = dto.Text.Trim();
            question.Type = dto.Type;
            question.Points = dto.Points;

            foreach (var option in question.AnswerOptions.ToList())
            {
                question.AnswerOptions.Remove(option);
                _optionRepository.Delete(option);
            }

            foreach (var option in newOptions)
            {
                question.AnswerOptions.Add(option);
            }

            await _questionRepository.SaveAsync();

            return MapToDto(question);
        }

        // GET BY ID
        public async Task<QuestionDto> GetByIdAsync(
            int questionId,
            int currentUserId)
        {
            var question = await _questionRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.AnswerOptions)
                .FirstOrDefaultAsync(x => x.Id == questionId);

            if (question == null)
                throw new KeyNotFoundException(
                    "Питання не знайдено");

            await GetOwnedTestAsync(
                question.TestId, currentUserId);

            return MapToDto(question);
        }
        // GET BY TEST
        public async Task<List<QuestionDto>> GetByTestAsync(
            int testId,
            int currentUserId)
        {
            await GetOwnedTestAsync(testId, currentUserId);

            var questions = await _questionRepository
                .Query()
                .AsNoTracking()
                .Include(x => x.AnswerOptions)
                .Where(x => x.TestId == testId)
                .OrderBy(x => x.Order)
                .ToListAsync();

            return questions.Select(MapToDto).ToList();
        }
        // CREATE
        public async Task<QuestionDto> CreateAsync(
            int testId,
            CreateQuestionDto dto,
            int currentUserId)
        {
            var test = await GetOwnedTestAsync(
                testId, currentUserId);

            EnsureEditable(test);
            await EnsureNoAttemptsAsync(testId);

            var options = BuildOptions(dto.AnswerOptions);

            TestQuestionValidator.Validate(
                dto.Text,
                dto.Type,
                dto.Points,
                options);

            var maxOrder = await _questionRepository
                .Query()
                .Where(x => x.TestId == testId)
                .Select(x => (int?)x.Order)
                .MaxAsync() ?? 0;

            var question = new Question
            {
                TestId = testId,
                Text = dto.Text.Trim(),
                Type = dto.Type,
                Points = dto.Points,
                Order = maxOrder + 1,

                AnswerOptions = options
            };

            await _questionRepository.AddAsync(question);
            await _questionRepository.SaveAsync();

            return MapToDto(question);
        }
        // PRIVATE HELPERS
        private async Task<Test> GetOwnedTestAsync(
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

            if (test.Course.CreatedByUserId != currentUserId)
                throw new ForbiddenException(
                    "Лише власник курсу може керувати питаннями");

            return test;
        }

        private static void EnsureEditable(Test test)
        {
            if (test.Course.IsArchived)
                throw new InvalidOperationException(
                    "Не можна змінювати тест архівованого курсу");

            if (test.IsArchived)
                throw new InvalidOperationException(
                    "Не можна змінювати архівований тест");

            if (test.IsPublished)
                throw new InvalidOperationException(
                    "Питання опублікованого тесту " +
                    "не можна редагувати");
        }

        private async Task EnsureNoAttemptsAsync(int testId)
        {
            var hasAttempts = await _attemptRepository
                .Query()
                .AnyAsync(x => x.TestId == testId);

            if (hasAttempts)
                throw new InvalidOperationException(
                    "Неможливо змінювати питання тесту, " +
                    "для якого вже існують спроби проходження");
        }

        private static List<AnswerOption> BuildOptions(
            List<CreateAnswerOptionDto>? options)
        {
            if (options == null || options.Count == 0)
                throw new InvalidOperationException(
                    "Потрібно вказати варіанти відповідей");

            if (options.Any(x => x == null))
                throw new InvalidOperationException(
                    "Варіант відповіді не може бути порожнім");

            return options
                .Select((x, index) => new AnswerOption
                {
                    Text = x!.Text?.Trim() ?? "",
                    IsCorrect = x.IsCorrect,
                    Order = index + 1
                })
                .ToList();
        }
        private static QuestionDto MapToDto(Question question)
        {
            return new QuestionDto
            {
                Id = question.Id,
                TestId = question.TestId,

                Text = question.Text,
                Type = question.Type,
                Points = question.Points,
                Order = question.Order,

                AnswerOptions = question.AnswerOptions
                    .OrderBy(x => x.Order)
                    .Select(x => new AnswerOptionDto
                    {
                        Id = x.Id,
                        Text = x.Text,
                        IsCorrect = x.IsCorrect,
                        Order = x.Order
                    })
                    .ToList()
            };
        }

    }
}