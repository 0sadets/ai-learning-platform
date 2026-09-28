using AiLearningPlatform.Models.DTOs.Auth;
using AiLearningPlatform.Models.DTOs.User;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponseDto>> Register(
            [FromBody] RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto);

            return Ok(result);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponseDto>> Login(
            [FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);

            return Ok(result);
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<UserProfileDto>> Me()
        {
            var result = await _authService.GetCurrentUserAsync();

            return Ok(result);
        }
        [Authorize]
        [HttpPut("me")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<UserProfileDto>> UpdateProfile(
            [FromForm] UpdateProfileDto dto)
        {
            var result = await _authService.UpdateProfileAsync(dto);

            return Ok(result);
        }
    }
}