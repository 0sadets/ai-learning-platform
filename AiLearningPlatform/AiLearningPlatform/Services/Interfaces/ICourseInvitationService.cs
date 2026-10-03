using AiLearningPlatform.Models.DTOs.CourseInvitations;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface ICourseInvitationService
    {
        Task<CourseInvitationDto> CreateAsync(
            int courseId,
            CreateCourseInvitationDto dto);

        Task<List<CourseInvitationDto>> GetCourseInvitationsAsync(
           int courseId);

        Task<List<CourseInvitationDto>> GetMyInvitationsAsync();


        Task AcceptAsync(int invitationId);

        Task DeclineAsync(int invitationId);

        Task CancelAsync(
            int courseId,
            int invitationId);
        Task<InvitationDetailsDto> GetByTokenAsync(string token);
    }
}