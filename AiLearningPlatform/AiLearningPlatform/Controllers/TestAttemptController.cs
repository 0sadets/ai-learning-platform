using AiLearningPlatform.Models.DTOs.TestAttempts;
using AiLearningPlatform.Services.Implementations;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/attempts")]
    public class TestAttemptController : ControllerBase
    {
        private readonly ITestAttemptService _attemptService;
        private readonly ICurrentUserService _currentUserService;

        public TestAttemptController(
            ITestAttemptService attemptService,
            ICurrentUserService currentUserService)
        {
            _attemptService = attemptService;
            _currentUserService = currentUserService;
        }

        [HttpGet("~/api/tests/{testId:int}/results")]
        public async Task<IActionResult> GetTestResults(
            int testId)
        {
            var result =
                await _attemptService.GetTestResultsForTeacherAsync(
                    testId,
                    _currentUserService.UserId);

            return Ok(result);
        }
        [HttpGet("{id:int}/details")]
        public async Task<IActionResult> GetAttemptDetails(
            int id)
        {
            var result =
                await _attemptService.GetAttemptDetailsForTeacherAsync(
                    id,
                    _currentUserService.UserId);

            return Ok(result);
        }

        [HttpPost("~/api/tests/{testId:int}/attempts")]
        public async Task<IActionResult> Start(int testId)
        {
            var result = await _attemptService.StartAsync(
                testId,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetInProgress(int id)
        {
            var result = await _attemptService.GetInProgressAsync(
                id,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpPost("{id:int}/submit")]
        public async Task<IActionResult> Submit(
            int id,
            [FromBody] SubmitTestAttemptDto dto)
        {
            var result = await _attemptService.SubmitAsync(
                id,
                dto,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpGet("~/api/tests/{testId:int}/my-attempts")]
        public async Task<IActionResult> GetMyAttempts(int testId)
        {
            var result = await _attemptService.GetMyAttemptsAsync(
                testId,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpGet("{id:int}/result")]
        public async Task<IActionResult> GetResult(int id)
        {
            var result = await _attemptService.GetResultAsync(
                id,
                _currentUserService.UserId);

            return Ok(result);
        }
    }
}