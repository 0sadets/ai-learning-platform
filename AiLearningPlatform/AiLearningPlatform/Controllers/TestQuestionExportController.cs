using System.Security.Claims;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/tests/{testId:int}/questions/export")]
public sealed class TestQuestionExportController : ControllerBase
{
    private readonly ITestQuestionExportService _exportService;

    public TestQuestionExportController(
        ITestQuestionExportService exportService)
    {
        _exportService = exportService;
    }

    [HttpGet]
    public async Task<IActionResult> Export(
        int testId,
        [FromQuery] string format = "xml",
        CancellationToken cancellationToken = default)
    {
        var userIdValue =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized();

        try
        {
            var result = await _exportService.ExportAsync(
                testId,
                userId,
                format,
                cancellationToken);

            return File(
                result.Content,
                result.ContentType,
                result.FileName);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}