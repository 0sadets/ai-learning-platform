namespace AiLearningPlatform.Services.Interfaces
{
    public interface IEmailService
    {
        Task SendCourseInvitationAsync(
           string email,
           string courseTitle,
           string inviterName,
           string invitationUrl);
    }
}
