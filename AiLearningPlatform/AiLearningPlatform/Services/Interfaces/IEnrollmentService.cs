using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Models.DTOs.Enrollments;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface IEnrollmentService
    {
        Task<List<EnrollmentDto>> GetCourseEnrollmentsAsync(int courseId);

        Task<List<CourseDto>> GetMyEnrolledCoursesAsync();

        Task RemoveEnrollmentAsync(int courseId, int userId);

        Task JoinPublicCourseAsync(int courseId);

        Task LeavePublicCourseAsync(int courseId);
    }
}
