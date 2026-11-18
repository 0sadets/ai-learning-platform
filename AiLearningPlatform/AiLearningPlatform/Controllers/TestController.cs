using AiLearningPlatform.Models.DTOs.Tests;
using AiLearningPlatform.Services.Implementations;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/tests")]
    public class TestController : ControllerBase
    {
        private readonly ITestService _testService;
        private readonly ICurrentUserService _currentUserService;
        private readonly QuestionConceptSuggestionService _suggestionService;
        public TestController(
            ITestService testService, 
            ICurrentUserService currentUserService,
            QuestionConceptSuggestionService suggestionService)
        {
            _testService = testService;
            _currentUserService = currentUserService;
            _suggestionService = suggestionService;
        }

        [HttpPost("{id:int}/knowledge-concepts/suggest")]
        [EnableRateLimiting("ai-generation")]
        public async Task<IActionResult> SuggestKnowledgeConcepts(
      int id,
      CancellationToken cancellationToken)
        {
            var result = await _suggestionService.SuggestAsync(
                id,
                _currentUserService.UserId,
                cancellationToken);

            return Ok(result);
        }

        [HttpPost("~/api/courses/{courseId:int}/tests/full")]
        public async Task<IActionResult> CreateFull(
            int courseId,
            [FromBody] SaveFullTestDto dto)
        {
            var result = await _testService.CreateFullAsync(
                courseId,
                dto,
                _currentUserService.UserId);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        [HttpPut("{id:int}/draft")]
        public async Task<IActionResult> SaveDraft(
            int id,
            [FromBody] SaveFullTestDto dto)
        {
            var result = await _testService.SaveDraftAsync(
                id,
                dto,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpPost("~/api/courses/{courseId:int}/tests")]
        public async Task<IActionResult> Create(
            int courseId,
            [FromBody] CreateTestDto dto)
        {
            var result = await _testService.CreateAsync(
                courseId,
                dto,
               _currentUserService.UserId );

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        [HttpGet("~/api/courses/{courseId:int}/tests")]
        public async Task<IActionResult> GetByCourse(
            int courseId)
        {
            var result = await _testService.GetByCourseAsync(
                courseId,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _testService.GetByIdAsync(
                id,
                 _currentUserService.UserId);

            return Ok(result);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdateTestDto dto)
        {
            var result = await _testService.UpdateAsync(
                id,
                dto,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _testService.DeleteAsync(
                id,
                _currentUserService.UserId);

            return NoContent();
        }

        [HttpPatch("{id:int}/publish")]
        public async Task<IActionResult> Publish(int id)
        {
            await _testService.PublishAsync(
                id,
                _currentUserService.UserId);    

            return Ok(new
            {
                message = "Тест успішно опубліковано"
            });
        }

        [HttpPatch("{id:int}/archive")]
        public async Task<IActionResult> Archive(int id)
        {
            await _testService.ArchiveAsync(
                id,
                _currentUserService.UserId);

            return Ok(new
            {
                message = "Тест успішно архівовано"
            });
        }
    }
}