using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Tests;
using AiLearningPlatform.Services.Implementations.Helpers;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations
{
    public class TestService : ITestService
    {
        private readonly IRepository<Test> _testRepository;
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;

        public TestService(
            IRepository<Test> testRepository,
            IRepository<Course> courseRepository,
            IRepository<Enrollment> enrollmentRepository)
        {
            _testRepository = testRepository;
            _courseRepository = courseRepository;
            _enrollmentRepository = enrollmentRepository;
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

            return tests.Select(MapToDto).ToList();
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

      
    }
}