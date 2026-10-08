using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations
{
    public class CourseAccessService : ICourseAccessService
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly IRepository<Enrollment> _enrollmentRepository;
        private readonly ICurrentUserService _currentUser;

        public CourseAccessService(
            IRepository<Course> courseRepository,
            IRepository<Enrollment> enrollmentRepository,
            ICurrentUserService currentUser)
        {
            _courseRepository = courseRepository;
            _enrollmentRepository = enrollmentRepository;
            _currentUser = currentUser;
        }
        public async Task<Course> GetForContentReadAsync(int courseId)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            var userId = _currentUser.UserId;

            if (course.CreatedByUserId == userId)
            {
                return course;
            }

            if (course.IsArchived)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до матеріалів цього курсу.");
            }

            var isEnrolled =
                await _enrollmentRepository.ExistsAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == userId);

            if (!isEnrolled)
            {
                throw new ForbiddenException(
                    "Матеріали доступні лише учасникам курсу.");
            }

            return course;
        }

        public async Task<Course> GetOwnedAsync(int courseId)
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
                    "У вас немає доступу до редагування цього курсу.");
            }

            return course;
        }

        public async Task<Course> GetForReadAsync(int courseId)
        {
            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == courseId);

            if (course == null)
            {
                throw new KeyNotFoundException(
                    "Курс не знайдено.");
            }

            var userId = _currentUser.UserId;

            if (course.CreatedByUserId == userId)
            {
                return course;
            }

            if (course.IsArchived)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до цього курсу.");
            }

            if (course.Visibility == CourseVisibility.Public)
            {
                return course;
            }

            var isEnrolled =
                await _enrollmentRepository.ExistsAsync(x =>
                    x.CourseId == courseId &&
                    x.UserId == userId);

            if (!isEnrolled)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до цього приватного курсу.");
            }

            return course;
        }
    }
}