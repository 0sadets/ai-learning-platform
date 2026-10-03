using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.CourseInvitations
{
    public class InvitationDetailsDto
    {
        public int Id { get; set; }

        public string CourseTitle { get; set; } = null!;

        public string? CourseDescription { get; set; }

        public string InvitedByUserName { get; set; } = null!;

        public CourseInvitationStatus Status { get; set; }

        public DateTime ExpiresAt { get; set; }

        public bool IsExpired { get; set; }
    }
}
