using AiLearningPlatform.Models.DTOs.TestQuestions;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ITestQuestionService
    {

        Task<List<int>> ReplaceKnowledgeConceptLinksAsync(
            int questionId,
            IReadOnlyCollection<int> conceptIds,
            int currentUserId);
        Task<QuestionDto> CreateAsync(
            int testId,
            CreateQuestionDto dto,
            int currentUserId);

        Task<List<QuestionDto>> GetByTestAsync(
            int testId,
            int currentUserId);

        Task<QuestionDto> GetByIdAsync(
            int questionId,
            int currentUserId);

        Task<QuestionDto> UpdateAsync(
            int questionId,
            UpdateQuestionDto dto,
            int currentUserId);

        Task DeleteAsync(
            int questionId,
            int currentUserId);

        Task ReorderAsync(
            int testId,
            ReorderQuestionsDto dto,
            int currentUserId);
    }
}