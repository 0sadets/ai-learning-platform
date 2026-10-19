using AiLearningPlatform.Models.DTOs.Tests;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ITestService
    {
        Task<TestDto> CreateAsync(
            int courseId,
            CreateTestDto dto,
            int currentUserId);

        Task<List<TestDto>> GetByCourseAsync(
            int courseId,
            int currentUserId);

        Task<TestDto> GetByIdAsync(
            int testId,
            int currentUserId);

        Task<TestDto> UpdateAsync(
            int testId,
            UpdateTestDto dto,
            int currentUserId);

        Task DeleteAsync(
            int testId,
            int currentUserId);

        Task PublishAsync(
            int testId,
            int currentUserId);

        Task ArchiveAsync(
            int testId,
            int currentUserId);

        Task<TestDto> CreateFullAsync(
            int courseId,
            SaveFullTestDto dto,
            int currentUserId);

        Task<TestDto> SaveDraftAsync(
            int testId,
            SaveFullTestDto dto,
            int currentUserId);
    }
}
