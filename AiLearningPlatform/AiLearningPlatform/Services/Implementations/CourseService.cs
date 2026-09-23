using AiLearningPlatform.Exceptions;
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Services.Implementations
{
    public class CourseService : ICourseService
    {
        private readonly IRepository<Course> _courseRepository;
        private readonly ICurrentUserService _currentUser;

        public CourseService(
            IRepository<Course> courseRepository,
            ICurrentUserService currentUser)
        {
            _courseRepository = courseRepository;
            _currentUser = currentUser;
        }

        public async Task<CourseDto> CreateAsync(CreateCourseDto dto)
        {
            var course = new Course
            {
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),
                CreatedByUserId = _currentUser.UserId,
                CreatedAt = DateTime.UtcNow,
                IsArchived = false
            };

            await _courseRepository.AddAsync(course);
            await _courseRepository.SaveAsync();

            var createdCourse = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .FirstAsync(x => x.Id == course.Id);

            return Map(createdCourse);
        }

        public async Task<CourseDto> GetByIdAsync(int id)
        {
            var course = await _courseRepository
                .Query()
                .Include(x => x.CreatedByUser)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (course == null)
            {
                throw new KeyNotFoundException("Курс не знайдено.");
            }

            return Map(course);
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

            return courses
                .Select(Map)
                .ToList();
        }

        public async Task<CourseDto> UpdateAsync(
            int id,
            UpdateCourseDto dto)
        {
            var course = await GetOwnedCourseAsync(id);

            course.Title = dto.Title.Trim();
            course.Description = dto.Description?.Trim();

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();

            var updatedCourse = await _courseRepository
               .Query()
               .Include(x => x.CreatedByUser)
               .FirstAsync(x => x.Id == course.Id);

            return Map(updatedCourse);
        }

        public async Task ArchiveAsync(int id)
        {
            var course = await GetOwnedCourseAsync(id);

            course.IsArchived = true;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();
        }

        public async Task RestoreAsync(int id)
        {
            var course = await GetOwnedCourseAsync(id);

            course.IsArchived = false;

            await _courseRepository.UpdateAsync(course);
            await _courseRepository.SaveAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var course = await GetOwnedCourseAsync(id);

            _courseRepository.Delete(course);

            await _courseRepository.SaveAsync();
        }

        private async Task<Course> GetOwnedCourseAsync(int id)
        {
            var userId = _currentUser.UserId;

            var course = await _courseRepository
                .Query()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (course == null)
            {
                throw new KeyNotFoundException("Курс не знайдено.");
            }

            if (course.CreatedByUserId != userId)
            {
                throw new ForbiddenException(
                    "У вас немає доступу до редагування цього курсу.");
            }

            return course;
        }

        private static CourseDto Map(Course course)
        {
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
                IsArchived = course.IsArchived
            };
        }
    }
}