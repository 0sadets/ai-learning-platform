using AiLearningPlatform.Models.DTOs.TestQuestions;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/questions")]
    public class TestQuestionController : ControllerBase
    {
        private readonly ITestQuestionService _questionService;
        private readonly ICurrentUserService _currentUserService;

        public TestQuestionController(
            ITestQuestionService questionService,
            ICurrentUserService currentUserService)
        {
            _questionService = questionService;
            _currentUserService = currentUserService;
        }

        [HttpPost("~/api/tests/{testId:int}/questions")]
        public async Task<IActionResult> Create(
            int testId,
            [FromBody] CreateQuestionDto dto)
        {
            var result = await _questionService.CreateAsync(
                testId,
                dto,
                _currentUserService.UserId);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        [HttpGet("~/api/tests/{testId:int}/questions")]
        public async Task<IActionResult> GetByTest(int testId)
        {
            var result = await _questionService.GetByTestAsync(
                testId,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _questionService.GetByIdAsync(
                id,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            int id,
            [FromBody] UpdateQuestionDto dto)
        {
            var result = await _questionService.UpdateAsync(
                id,
                dto,
                _currentUserService.UserId);

            return Ok(result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _questionService.DeleteAsync(
                id,
                _currentUserService.UserId);

            return NoContent();
        }

        [HttpPut("~/api/tests/{testId:int}/questions/reorder")]
        public async Task<IActionResult> Reorder(
            int testId,
            [FromBody] ReorderQuestionsDto dto)
        {
            await _questionService.ReorderAsync(
                testId,
                dto,
                _currentUserService.UserId);

            return NoContent();
        }

        [HttpPut("{id:int}/knowledge-concepts")]
        public async Task<IActionResult> ReplaceKnowledgeConceptLinks(
            int id,
            [FromBody] UpdateQuestionConceptLinksDto dto)
        {
            var conceptIds = await _questionService
                .ReplaceKnowledgeConceptLinksAsync(
                    id,
                    dto.KnowledgeConceptIds,
                    _currentUserService.UserId);

            return Ok(new
            {
                questionId = id,
                knowledgeConceptIds = conceptIds
            });
        }
    }
}