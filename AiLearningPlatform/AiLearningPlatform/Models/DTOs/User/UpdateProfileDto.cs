using System.ComponentModel.DataAnnotations;

namespace AiLearningPlatform.Models.DTOs.User
{
    public class UpdateProfileDto
    {
        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = null!;

        [Phone]
        [MaxLength(30)]
        public string? PhoneNumber { get; set; }

        public DateOnly? DateOfBirth { get; set; }
        public IFormFile? Avatar { get; set; }

        public bool RemoveAvatar { get; set; } = false;
    }
}
