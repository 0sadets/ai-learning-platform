using AiLearningPlatform.Models.DTOs.Auth;
using AiLearningPlatform.Models.DTOs.User;

namespace AiLearningPlatform.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);

        Task<AuthResponseDto> LoginAsync(LoginDto dto);

        Task<UserProfileDto> GetCurrentUserAsync();

        Task<UserProfileDto> UpdateProfileAsync(
            UpdateProfileDto dto);
    }
}
