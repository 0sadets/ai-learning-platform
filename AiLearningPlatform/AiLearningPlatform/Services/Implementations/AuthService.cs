using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Models;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.DTOs.Auth;
using AiLearningPlatform.Models.DTOs.User;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AiLearningPlatform.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly JwtSettings _jwtSettings;
        private readonly ICurrentUserService _currentUser;
        private readonly IFileStorageService _fileStorageService;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            IOptions<JwtSettings> jwtSettings,
            ICurrentUserService currentUser,
            IFileStorageService fileStorageService)
        {
            _userManager = userManager;
            _jwtSettings = jwtSettings.Value;
            _currentUser = currentUser;
            _fileStorageService = fileStorageService;
        }
        public async Task<UserProfileDto> GetCurrentUserAsync()
        {
            var user = await _userManager.FindByIdAsync(
                _currentUser.UserId.ToString());

            if (user == null)
            {
                throw new KeyNotFoundException(
                    "Користувача не знайдено.");
            }

            return MapProfile(user);
        }
        public async Task<UserProfileDto> UpdateProfileAsync(
    UpdateProfileDto dto)
        {
            var user = await _userManager.FindByIdAsync(
                _currentUser.UserId.ToString());

            if (user == null)
            {
                throw new KeyNotFoundException(
                    "Користувача не знайдено.");
            }

            if (dto.DateOfBirth.HasValue &&
                dto.DateOfBirth.Value >
                DateOnly.FromDateTime(DateTime.UtcNow))
            {
                throw new InvalidOperationException(
                    "Дата народження не може бути в майбутньому.");
            }

            if (dto.Avatar != null && dto.RemoveAvatar)
            {
                throw new InvalidOperationException(
                    "Не можна одночасно встановити та видалити аватар.");
            }

            string? newAvatarStorageKey = null;
            var oldAvatarStorageKey = user.AvatarStorageKey;

            // =========================================
            // UPLOAD NEW AVATAR
            // =========================================

            if (dto.Avatar != null)
            {
                ValidateAvatar(dto.Avatar);

                var extension =
                    GetAvatarExtension(dto.Avatar.ContentType);

                newAvatarStorageKey =
                    $"users/{user.Id}/avatar/{Guid.NewGuid()}{extension}";

                await _fileStorageService.UploadAsync(
                    dto.Avatar,
                    newAvatarStorageKey);

                user.AvatarStorageKey = newAvatarStorageKey;
            }

            // =========================================
            // REMOVE AVATAR
            // =========================================

            if (dto.RemoveAvatar)
            {
                user.AvatarStorageKey = null;
            }

            // =========================================
            // UPDATE PROFILE
            // =========================================

            user.FirstName = dto.FirstName.Trim();
            user.LastName = dto.LastName.Trim();

            user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber)
                ? null
                : dto.PhoneNumber.Trim();

            user.DateOfBirth = dto.DateOfBirth;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                // Новий файл уже потрапив у R2,
                // але БД не оновилася -> прибираємо orphan.
                if (newAvatarStorageKey != null)
                {
                    await _fileStorageService.DeleteAsync(
                        newAvatarStorageKey);
                }

                var errors = string.Join(
                    "; ",
                    result.Errors.Select(x => x.Description));

                throw new InvalidOperationException(errors);
            }

            // =========================================
            // DELETE OLD AVATAR
            // =========================================

            if (oldAvatarStorageKey != null &&
                (newAvatarStorageKey != null || dto.RemoveAvatar))
            {
                await _fileStorageService.DeleteAsync(
                    oldAvatarStorageKey);
            }

            return MapProfile(user);
        }
        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);

            if (existingUser != null)
            {
                throw new InvalidOperationException(
                    "Користувач з такою електронною поштою вже існує.");
            }

            var user = new ApplicationUser
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Email = dto.Email.Trim(),
                UserName = dto.Email.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(
                user,
                dto.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(x => x.Description));

                throw new InvalidOperationException(errors);
            }

            return await GenerateAuthResponseAsync(user);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                throw new UnauthorizedAccessException(
                    "Неправильна електронна пошта або пароль.");
            }

            var passwordIsValid =
                await _userManager.CheckPasswordAsync(
                    user,
                    dto.Password);

            if (!passwordIsValid)
            {
                throw new UnauthorizedAccessException(
                    "Неправильна електронна пошта або пароль.");
            }

            return await GenerateAuthResponseAsync(user);
        }

        // PRIVATE HELPERS

        private static void ValidateAvatar(IFormFile file)
        {
            const long maxFileSize = 5 * 1024 * 1024;

            if (file.Length == 0)
            {
                throw new InvalidOperationException(
                    "Файл аватара порожній.");
            }

            if (file.Length > maxFileSize)
            {
                throw new InvalidOperationException(
                    "Розмір аватара не може перевищувати 5 MB.");
            }

            var allowedContentTypes = new[]
            {
                "image/jpeg",
                "image/png",
                "image/webp"
            };

            if (!allowedContentTypes.Contains(
                    file.ContentType,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Дозволені формати аватара: JPG, PNG, WEBP.");
            }
        }
        private static string GetAvatarExtension(
            string contentType)
        {
            return contentType.ToLowerInvariant() switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",

                _ => throw new InvalidOperationException(
                    "Непідтримуваний формат аватара.")
            };
        }
        private UserProfileDto MapProfile(
            ApplicationUser user)
        {
            return new UserProfileDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                DateOfBirth = user.DateOfBirth,
                CreatedAt = user.CreatedAt,

                AvatarUrl = string.IsNullOrWhiteSpace(
                    user.AvatarStorageKey)
                        ? null
                        : _fileStorageService.GetPresignedUrl(
                            user.AvatarStorageKey,
                            TimeSpan.FromHours(24))
            };
        }
        private async Task<AuthResponseDto> GenerateAuthResponseAsync(
            ApplicationUser user)
        {
            var expiration = DateTime.UtcNow.AddMinutes(
                _jwtSettings.ExpirationMinutes);

            var claims = new List<Claim>
            {
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    user.Id.ToString()),

                new Claim(
                    JwtRegisteredClaimNames.Email,
                    user.Email ?? string.Empty),

                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),

                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.Email ?? string.Empty)
            };

            var roles = await _userManager.GetRolesAsync(user);

            foreach (var role in roles)
            {
                claims.Add(
                    new Claim(
                        ClaimTypes.Role,
                        role));
            }

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_jwtSettings.Key));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: expiration,
                signingCredentials: credentials);

            var tokenValue =
                new JwtSecurityTokenHandler()
                    .WriteToken(token);

            return new AuthResponseDto
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                Token = tokenValue,
                TokenExpiration = expiration
            };
        }
    }
}