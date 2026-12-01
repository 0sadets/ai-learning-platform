using System.Security.Claims;
using AiLearningPlatform.Models.DTOs.TestQuestions;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/questions/import")]
public class TestQuestionImportController : ControllerBase
{
    private readonly ITestQuestionImportService _importService;

    public TestQuestionImportController(ITestQuestionImportService importService)
    {
        _importService = importService;
    }

    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<QuestionImportPreviewDto>> Preview(
        int courseId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        if (file == null)
            return BadRequest(new { message = "Передайте файл у полі file." });

        try
        {
            return Ok(await _importService.PreviewAsync(
                courseId, userId, file, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
