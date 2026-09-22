using System.Security.Claims;
using AiLearningPlatform.Services.Interfaces;

namespace AiLearningPlatform.Services.Implementations
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(
            IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int UserId
        {
            get
            {
                var value = _httpContextAccessor
                    .HttpContext?
                    .User
                    .FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(value) ||
                    !int.TryParse(value, out var userId))
                {
                    throw new UnauthorizedAccessException(
                        "Користувач не авторизований.");
                }

                return userId;
            }
        }

        public string? Email =>
            _httpContextAccessor
                .HttpContext?
                .User
                .FindFirstValue(ClaimTypes.Name);

        public bool IsAuthenticated =>
            _httpContextAccessor
                .HttpContext?
                .User
                .Identity?
                .IsAuthenticated == true;
    }
}