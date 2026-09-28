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

        public AuthService(
            UserManager<ApplicationUser> userManager,
            IOptions<JwtSettings> jwtSettings,
            ICurrentUserService currentUser)
        {
            _userManager = userManager;
            _jwtSettings = jwtSettings.Value;
            _currentUser = currentUser;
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
                dto.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                throw new InvalidOperationException(
                    "Дата народження не може бути в майбутньому.");
            }

            user.FirstName = dto.FirstName.Trim();
            user.LastName = dto.LastName.Trim();

            user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber)
                ? null
                : dto.PhoneNumber.Trim();

            user.DateOfBirth = dto.DateOfBirth;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    result.Errors.Select(x => x.Description));

                throw new InvalidOperationException(errors);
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
        private static UserProfileDto MapProfile(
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
                CreatedAt = user.CreatedAt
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