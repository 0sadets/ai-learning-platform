using AiLearningPlatform.Models.DTOs.TestAttempts;
using AiLearningPlatform.Models.DTOs.TestResults;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ITestAttemptService
    {
        Task<TestAttemptDto> StartAsync(
            int testId,
            int currentUserId);

        Task<TestAttemptDto> GetInProgressAsync(
            int attemptId,
            int currentUserId);

        Task<TestAttemptResultDto> SubmitAsync(
            int attemptId,
            SubmitTestAttemptDto dto,
            int currentUserId);

        Task<List<TestAttemptResultDto>> GetMyAttemptsAsync(
            int testId,
            int currentUserId);

        Task<TestAttemptResultDto> GetResultAsync(
            int attemptId,
            int currentUserId);

        Task<TeacherTestResultsDto> GetTestResultsForTeacherAsync(
            int testId,
            int currentUserId);

        Task<TeacherAttemptDetailsDto> GetAttemptDetailsForTeacherAsync(
            int attemptId,
            int currentUserId);
    }
}