using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.DTOs.CourseInvitations
{
    public class CourseInvitationDto
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public string CourseTitle { get; set; } = null!;

        public string Email { get; set; } = null!;

        public int? InvitedUserId { get; set; }

        public string? InvitedUserName { get; set; }

        public int InvitedByUserId { get; set; }

        public string InvitedByUserName { get; set; } = null!;

        public CourseInvitationStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public DateTime? RespondedAt { get; set; }

    }
}