using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Models.Domain.Entities
{
    public class CourseInvitation
    {
        public int Id { get; set; }

        public int CourseId { get; set; }
        public Course Course { get; set; } = null!;

        public string Email { get; set; } = null!;

        public int InvitedByUserId { get; set; }
        public ApplicationUser InvitedByUser { get; set; } = null!;

        public int? InvitedUserId { get; set; }
        public ApplicationUser? InvitedUser { get; set; }

        public string TokenHash { get; set; } = null!;

        public CourseInvitationStatus Status { get; set; }
            = CourseInvitationStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAt { get; set; }

        public DateTime? RespondedAt { get; set; }
    }
}