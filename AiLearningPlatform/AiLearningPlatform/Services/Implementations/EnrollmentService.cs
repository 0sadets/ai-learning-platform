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

        public EnrollmentService(
            IRepository<Enrollment> enrollmentRepository,
            IRepository<Course> courseRepository,
            UserManager<ApplicationUser> userManager,
            ICurrentUserService currentUser)
        {
            _enrollmentRepository = enrollmentRepository;
            _courseRepository = courseRepository;
            _userManager = userManager;
            _currentUser = currentUser;
        }
        public async Task EnrollUserAsync(
            int courseId,
            EnrollUserDto dto)
        {
            var course = await GetOwnedCourseAsync(courseId);

            if (course.IsArchived)
            {
                throw new InvalidOperationException(
                    "Неможливо додати користувача до архівованого курсу.");
            }

            var email = dto.Email.Trim();

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                throw new KeyNotFoundException(
                    "Користувача з такою електронною поштою не знайдено.");
            }

            if (user.Id == course.CreatedByUserId)
            {
                throw new InvalidOperationException(
                    "Автор курсу не може бути зарахований на власний курс.");
            }

            var alreadyEnrolled = await _enrollmentRepository
                .ExistsAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == user.Id);

            if (alreadyEnrolled)
            {
                throw new InvalidOperationException(
                    "Користувач уже зарахований на цей курс.");
            }

            var enrollment = new Enrollment
            {
                CourseId = courseId,
                UserId = user.Id,
                EnrolledAt = DateTime.UtcNow,
                Source = EnrollmentSource.AddedByTeacher
            };

            await _enrollmentRepository.AddAsync(enrollment);
            await _enrollmentRepository.SaveAsync();

            // TODO:
            // Після реалізації EmailService тут можна буде
            // надіслати користувачу повідомлення про додавання до курсу.
            //
            // await _emailService.SendCourseEnrollmentEmailAsync(
            //     user.Email!,
            //     course.Title);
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
                .Select(x => MapCourse(x.Course))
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

            // TODO:
            // Тут пізніше можна надіслати email про видалення з курсу.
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

        private static EnrollmentDto MapEnrollment(
            Enrollment enrollment)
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
                Source = enrollment.Source
            };
        }

        private static CourseDto MapCourse(Course course)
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
                IsArchived = course.IsArchived
            };
        }





    }
}
