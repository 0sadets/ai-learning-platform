using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations
{
    public class CourseService : ICourseService
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IRepository<CourseMaterial> _courseMaterialRepository;
        private readonly IRepository<Test> _testRepository;
        private readonly ICourseAccessService _courseAccess;
        public CourseService(
             IRepository<Course> courseRepository,
             IRepository<Enrollment> enrollmentRepository,
             IRepository<CourseMaterial> courseMaterialRepository,
             IRepository<Test> testRepository,
             ICurrentUserService currentUser,
             IFileStorageService fileStorageService,
             ICourseAccessService courseAccess)
        {
            _courseRepository = courseRepository;
            _enrollmentRepository = enrollmentRepository;
            _courseMaterialRepository = courseMaterialRepository;
            _testRepository = testRepository;
            _currentUser = currentUser;
            _fileStorageService = fileStorageService;
            _courseAccess = courseAccess;
        }

        // image
        public async Task<CourseImageDto> UploadImageAsync(
            int courseId,
            IFormFile file,
            int currentUserId)
        {
            var course = await _courseRepository.GetByIdAsync(courseId);

            if (course == null)
                throw new KeyNotFoundException(
                    "Курс не знайдено");

            if (course.CreatedByUserId != currentUserId)
                throw new ForbiddenException(
                    "Ви не маєте прав для редагування цього курсу");

            if (file == null || file.Length == 0)
                throw new InvalidOperationException(
                    "Файл не передано");

            const long maxFileSize = 5 * 1024 * 1024; // 5 MB

            if (file.Length > maxFileSize)
                throw new InvalidOperationException(
                    "Максимальний розмір зображення — 5 MB");

            var allowedContentTypes = new[]
            {
                "image/jpeg",
                "image/png",
                "image/webp"
            };

            if (!allowedContentTypes.Contains(
                    file.ContentType,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Дозволені формати зображення: JPG, PNG, WEBP");
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            var allowedExtensions = new[]
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

            if (!allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException(
                    "Дозволені формати зображення: JPG, PNG, WEBP");
            }

            var oldStorageKey = course.ImageStorageKey;

            var storageKey =
                $"courses/{courseId}/image/{Guid.NewGuid()}{extension}";

            await _fileStorageService.UploadAsync(
                file,
                storageKey);

            course.ImageStorageKey = storageKey;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();

            if (!string.IsNullOrWhiteSpace(oldStorageKey))
            {
                await _fileStorageService.DeleteAsync(oldStorageKey);
            }

            var imageUrl = _fileStorageService.GetPresignedUrl(
                storageKey,
                TimeSpan.FromMinutes(30));

            return new CourseImageDto
            {
                ImageUrl = imageUrl
            };
        }

        public async Task DeleteImageAsync(
            int courseId,
            int currentUserId)
        {
            var course = await _courseRepository.GetByIdAsync(courseId);

            if (course == null)
                throw new KeyNotFoundException(
                    "Курс не знайдено");

            if (course.CreatedByUserId != currentUserId)
                throw new ForbiddenException(
                    "Ви не маєте прав для редагування цього курсу");

            if (string.IsNullOrWhiteSpace(course.ImageStorageKey))
                return;

            var storageKey = course.ImageStorageKey;

            course.ImageStorageKey = null;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();

            await _fileStorageService.DeleteAsync(storageKey);
        }

        public async Task<CourseDto> CreateAsync(
            CreateCourseDto dto)
        {
            var userId = _currentUser.UserId;

            var course = new Course
            {
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow,
                IsArchived = false,
                Visibility = dto.Visibility
            };

            await _courseRepository.AddAsync(course);
            await _courseRepository.SaveAsync();

            var createdCourse = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .FirstAsync(x => x.Id == course.Id);

            return Map(
                createdCourse,
                userId,
                isEnrolled: false);
        }
        public async Task<CourseDetailsDto> GetByIdAsync(int id)
        {
            var userId = _currentUser.UserId;

            await _courseAccess.GetForReadAsync(id);

            var course = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .FirstAsync(x => x.Id == id);

            var studentsCount = await _enrollmentRepository
                .Query()
                .CountAsync(x => x.CourseId == course.Id);

            var isOwner =
                course.CreatedByUserId == userId;

            var materialsCount = await _courseMaterialRepository
                .Query()
                .CountAsync(x => x.CourseId == course.Id);

            var testsCount = await _testRepository
                .Query()
                .CountAsync(x =>
                    x.CourseId == course.Id &&
                    !x.IsArchived &&
                    (isOwner || x.IsPublished));

            var isEnrolled = await _enrollmentRepository
                .ExistsAsync(x =>
                    x.CourseId == course.Id &&
                    x.UserId == userId);

            string? imageUrl = null;

            if (!string.IsNullOrWhiteSpace(course.ImageStorageKey))
            {
                imageUrl = _fileStorageService.GetPresignedUrl(
                    course.ImageStorageKey,
                    TimeSpan.FromMinutes(30));
            }

            return new CourseDetailsDto
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,

                CreatedByUserId = course.CreatedByUserId,
                CreatedByUserName = course.CreatedByUser == null
                    ? string.Empty
                    : $"{course.CreatedByUser.FirstName} {course.CreatedByUser.LastName}",

                CreatedAt = course.CreatedAt,
                IsArchived = course.IsArchived,
                Visibility = course.Visibility,

                ImageUrl = imageUrl,

                IsEnrolled = isEnrolled,
                IsOwner = isOwner,

                StudentsCount = studentsCount,
                MaterialsCount = materialsCount,
                TestsCount = testsCount
            };
        }
        public async Task<List<CourseDto>> GetPublicCoursesAsync()
        {
            var userId = _currentUser.UserId;

            var courses = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .Where(x =>
                    x.Visibility == CourseVisibility.Public &&
                    !x.IsArchived)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            var courseIds = courses
                .Select(x => x.Id)
                .ToList();

            var enrolledCourseIds = await _enrollmentRepository
                .Query()
                .Where(x =>
                    x.UserId == userId &&
                    courseIds.Contains(x.CourseId))
                .Select(x => x.CourseId)
                .ToListAsync();

            var enrolledCourseIdsSet =
                enrolledCourseIds.ToHashSet();

            return courses
                .Select(course =>
                    Map(
                        course,
                        userId,
                        enrolledCourseIdsSet.Contains(course.Id)))
                .ToList();
        }
        public async Task<List<CourseDto>> GetMyCoursesAsync()
        {
            var userId = _currentUser.UserId;

            var courses = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .Where(x =>
                    x.CreatedByUserId == userId &&
                    !x.IsArchived)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            var courseIds = courses
                .Select(x => x.Id)
                .ToList();

            var enrolledCourseIds = await _enrollmentRepository
                .Query()
                .Where(x =>
                    x.UserId == userId &&
                    courseIds.Contains(x.CourseId))
                .Select(x => x.CourseId)
                .ToListAsync();

            var enrolledCourseIdsSet =
                enrolledCourseIds.ToHashSet();

            return courses
                .Select(course =>
                    Map(
                        course,
                        userId,
                        enrolledCourseIdsSet.Contains(course.Id)))
                .ToList();
        }
        public async Task<CourseDto> UpdateAsync(
            int id,
            UpdateCourseDto dto)
        {
            var userId = _currentUser.UserId;

            var course = await _courseAccess.GetOwnedAsync(id);

            course.Title = dto.Title.Trim();
            course.Description = dto.Description?.Trim();
            course.Visibility = dto.Visibility;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();

            var updatedCourse = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .FirstAsync(x => x.Id == course.Id);

            var isEnrolled =
                await _enrollmentRepository.ExistsAsync(x =>
                    x.CourseId == course.Id &&
                    x.UserId == userId);

            return Map(
                updatedCourse,
                userId,
                isEnrolled);
        }
        public async Task ArchiveAsync(int id)
        {
            var course = await _courseAccess.GetOwnedAsync(id);

            course.IsArchived = true;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();
        }

        public async Task RestoreAsync(int id)
        {
            var course = await _courseAccess.GetOwnedAsync(id);

            course.IsArchived = false;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var course = await _courseAccess.GetOwnedAsync(id);

            var hasProtectedTests = await _testRepository
                .Query()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.CourseId == id &&
                    (
                        x.IsPublished ||
                        x.Attempts.Any()
                    ));

            if (hasProtectedTests)
            {
                throw new InvalidOperationException(
                    "Неможливо видалити курс, оскільки він містить " +
                    "опубліковані тести або історію проходжень студентів. " +
                    "Ви можете архівувати цей курс.");
            }

            _courseRepository.Delete(course);

            await _courseRepository.SaveAsync();
        }

        private CourseDto Map(
            Course course,
            int userId,
            bool isEnrolled)
        {
            string? imageUrl = null;

            if (!string.IsNullOrWhiteSpace(course.ImageStorageKey))
            {
                imageUrl = _fileStorageService.GetPresignedUrl(
                    course.ImageStorageKey,
                    TimeSpan.FromMinutes(30));
            }

            return new CourseDto
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,

                CreatedByUserId = course.CreatedByUserId,

                CreatedByUserName = course.CreatedByUser == null
                    ? string.Empty
                    : $"{course.CreatedByUser.FirstName} {course.CreatedByUser.LastName}",

                CreatedAt = course.CreatedAt,
                IsArchived = course.IsArchived,
                Visibility = course.Visibility,

                ImageUrl = imageUrl,

                IsEnrolled = isEnrolled,

                IsOwner = course.CreatedByUserId == userId
            };
        }
    }
}