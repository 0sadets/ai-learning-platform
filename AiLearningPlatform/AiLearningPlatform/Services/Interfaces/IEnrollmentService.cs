using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Models.DTOs.Enrollments;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface IEnrollmentService
    {
        Task EnrollUserAsync(int courseId, EnrollUserDto dto);

        Task<List<EnrollmentDto>> GetCourseEnrollmentsAsync(int courseId);

        Task<List<CourseDto>> GetMyEnrolledCoursesAsync();

        Task RemoveEnrollmentAsync(int courseId, int userId);
    }
}
