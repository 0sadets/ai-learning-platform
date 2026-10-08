using AiLearningPlatform.Models.Domain.Entities;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ICourseAccessService
    {
        Task<Course> GetForReadAsync(int courseId);

        Task<Course> GetOwnedAsync(int courseId);

        Task<Course> GetForContentReadAsync(int courseId);
    }
}
