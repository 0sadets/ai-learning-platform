using AiLearningPlatform.Models.DTOs.CourseMaterials;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ICourseMaterialService
    {
        Task<CourseMaterialDto> CreateAsync(
            int courseId,
            CreateCourseMaterialDto dto);

        Task<List<CourseMaterialDto>> GetByCourseIdAsync(int courseId);

        Task DeleteAsync(
            int courseId,
            int materialId);

        Task<CourseMaterialDto> UpdateAsync(
            int courseId,
            int materialId,
            UpdateCourseMaterialDto dto);


    }
}
