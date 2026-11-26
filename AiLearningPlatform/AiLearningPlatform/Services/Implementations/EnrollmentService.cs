using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Models.DTOs.Enrollments;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly IRepository<Course> _courseRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICurrentUserService _currentUser;
        private readonly IFileStorageService _fileStorageService;
        public EnrollmentService(
            IRepository<Enrollment> enrollmentRepository,
            IRepository<Course> courseRepository,
            UserManager<ApplicationUser> userManager,
            ICurrentUserService currentUser,
            IFileStorageService fileStorageService)
        {
            _enrollmentRepository = enrollmentRepository;
            _courseRepository = courseRepository;
            _userManager = userManager;
            _currentUser = currentUser;
            _fileStorageService = fileStorageService;
        }

        public async Task JoinPublicCourseAsync(int courseId)
        {
            var userId = _currentUser.UserId;

            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            if (course.IsArchived)
            {
                throw new InvalidOperationException(
                    "Неможливо приєднатися до архівованого курсу.");
            }

            if (course.Visibility != CourseVisibility.Public)
            {
                throw new ForbiddenException(
                    "Самостійне приєднання доступне лише для публічних курсів.");
            }

            if (course.CreatedByUserId == userId)
            {
                throw new InvalidOperationException(
                    "Автор курсу не може приєднатися до власного курсу.");
            }

            var alreadyEnrolled =
                await _enrollmentRepository.ExistsAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == userId);

            if (alreadyEnrolled)
            {
                throw new InvalidOperationException(
                    "Ви вже зараховані на цей курс.");
            }

            var enrollment = new Enrollment
            {
                CourseId = courseId,
                UserId = userId,
                EnrolledAt = DateTime.UtcNow,
                Source = EnrollmentSource.SelfEnrolled
            };

            await _enrollmentRepository.AddAsync(enrollment);
            await _enrollmentRepository.SaveAsync();
        }

        public async Task LeavePublicCourseAsync(int courseId)
        {
            var userId = _currentUser.UserId;

            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            if (course.Visibility != CourseVisibility.Public)
            {
                throw new ForbiddenException(
                    "Самостійний вихід доступний лише для публічних курсів.");
            }

            if (course.CreatedByUserId == userId)
            {
                throw new InvalidOperationException(
                    "Автор курсу не є учасником власного курсу.");
            }

            var enrollment =
                await _enrollmentRepository
                    .FirstOrDefaultAsync(x =>
                        x.CourseId == courseId &&
                        x.UserId == userId);

            if (enrollment == null)
            {
                throw new InvalidOperationException(
                    "Ви не зараховані на цей курс.");
            }

            _enrollmentRepository.Delete(enrollment);

            await _enrollmentRepository.SaveAsync();
        }
      
        public async Task<List<EnrollmentDto>>
            GetCourseEnrollmentsAsync(int courseId)
        {
            await GetOwnedCourseAsync(courseId);

            var enrollments = await _enrollmentRepository
                .Query()
                .Include(x => x.User)
                .Where(x => x.CourseId == courseId)
                .OrderBy(x => x.User.LastName)
                .ThenBy(x => x.User.FirstName)
                .ToListAsync();

            return enrollments
                .Select(MapEnrollment)
                .ToList();
        }

        public async Task<List<CourseDto>>
            GetMyEnrolledCoursesAsync()
        {
            var userId = _currentUser.UserId;

            var enrollments = await _enrollmentRepository
                .Query()
                .Include(x => x.Course)
                    .ThenInclude(x => x.CreatedByUser)
                .Where(x =>
                    x.UserId == userId &&
                    !x.Course.IsArchived)
                .OrderByDescending(x => x.EnrolledAt)
                .ToListAsync();

            return enrollments
            .Select(x => MapCourse(x.Course, userId))
            .ToList();
        }

        public async Task RemoveEnrollmentAsync(
            int courseId,
            int userId)
        {
            await GetOwnedCourseAsync(courseId);

            var enrollment = await _enrollmentRepository
                .FirstOrDefaultAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == userId);

            if (enrollment == null)
            {
                throw new KeyNotFoundException(
                    "Користувач не зарахований на цей курс.");
            }

            _enrollmentRepository.Delete(enrollment);

            await _enrollmentRepository.SaveAsync();

        }

        private async Task<Course> GetOwnedCourseAsync(int courseId)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            if (course.CreatedByUserId != _currentUser.UserId)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до керування учасниками цього курсу.");
            }

            return course;
        }

        private EnrollmentDto MapEnrollment(Enrollment enrollment)
        {
            return new EnrollmentDto
            {
                Id = enrollment.Id,
                CourseId = enrollment.CourseId,
                UserId = enrollment.UserId,
                FirstName = enrollment.User.FirstName,
                LastName = enrollment.User.LastName,
                Email = enrollment.User.Email ?? string.Empty,
                EnrolledAt = enrollment.EnrolledAt,
                Source = enrollment.Source,
                AvatarUrl = !string.IsNullOrWhiteSpace(enrollment.User.AvatarStorageKey)
                    ? _fileStorageService.GetPresignedUrl(
                        enrollment.User.AvatarStorageKey,
                        TimeSpan.FromHours(1))
                    : null
            };
        }

        private CourseDto MapCourse(Course course, int userId)
        {
            return new CourseDto
            {
                Id = course.Id,
                Title = course.Title,
                Description = course.Description,
                CreatedByUserId = course.CreatedByUserId,
                CreatedByUserName =
                    $"{course.CreatedByUser.FirstName} {course.CreatedByUser.LastName}",
                CreatedAt = course.CreatedAt,
                IsArchived = course.IsArchived,
                Visibility = course.Visibility,

                ImageUrl = !string.IsNullOrEmpty(course.ImageStorageKey)
                    ? _fileStorageService.GetPresignedUrl(course.ImageStorageKey)
                    : null,

                IsEnrolled = true,
                IsOwner = course.CreatedByUserId == userId
            };
        }

    }
}
