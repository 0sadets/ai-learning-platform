namespace AiLearningPlatform.Models.DTOs.User
{
    public class UserProfileDto
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? PhoneNumber { get; set; }

        public DateOnly? DateOfBirth { get; set; }

        public DateTime CreatedAt { get; set; }
        public string? AvatarUrl { get; set; }
    }
}
