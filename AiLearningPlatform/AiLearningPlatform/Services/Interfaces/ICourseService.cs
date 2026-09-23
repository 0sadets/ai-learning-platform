using AiLearningPlatform.Models.DTOs.Courses;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ICourseService
    {
        Task<CourseDto> CreateAsync(CreateCourseDto dto);

        Task<CourseDto> GetByIdAsync(int id);

        Task<List<CourseDto>> GetMyCoursesAsync();

        Task<CourseDto> UpdateAsync(int id, UpdateCourseDto dto);

        Task ArchiveAsync(int id);

        Task RestoreAsync(int id);

        Task DeleteAsync(int id);
    }
}
