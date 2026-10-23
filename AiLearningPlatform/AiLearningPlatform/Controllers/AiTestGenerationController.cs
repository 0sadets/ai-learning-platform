
using AiLearningPlatform.Infrastructure.Options;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Exceptions;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/ai")]
public sealed class AiTestGenerationController : ControllerBase
{
    private readonly IAiTestGenerationService _generationService;
    private readonly ILogger<AiTestGenerationController> _logger;
    private readonly AiOptions _aiOptions;
    private readonly IWebHostEnvironment _environment;
    public AiTestGenerationController(
        IAiTestGenerationService generationService,
        ILogger<AiTestGenerationController> logger,
        IOptions<AiOptions> aiOptions,
        IWebHostEnvironment environment)
    {
        _generationService = generationService;
        _logger = logger;
        _aiOptions = aiOptions.Value;
        _environment = environment;
    }
    // поки тестовий, робочий для перевірок
    [HttpPost("generate-questions")]
    [EnableRateLimiting("ai-generation")]
    [ProducesResponseType(
        typeof(AiTestGenerationResultDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GenerateQuestions(
        int courseId,
        [FromBody] AiTestGenerationRequestDto dto,
        CancellationToken cancellationToken)
    {

        if (!_aiOptions.GenerationEnabled)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "AI-генерація тимчасово недоступна."
                });
        }

        try
        {
            var result = await _generationService.GenerateAsync(
                courseId,
                dto,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (NotSupportedException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (LlmProviderException ex)
        {
            _logger.LogWarning(
                "Помилка AI API: {Message}",
                ex.Message);

            return Problem(
                title: "Помилка AI-провайдера",
                detail: "Не вдалося отримати відповідь " +
                        "від мовної моделі.",
                statusCode: StatusCodes.Status502BadGateway);
        }

        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(
                ex,
                "Помилка AI-генерації для курсу {CourseId}",
                courseId);

            return Problem(
                title: "Не вдалося згенерувати запитання",
                detail: _environment.IsDevelopment()
                    ? ex.Message
                    : "Не вдалося підготувати коректний результат. " +
                      "Перевір вибрані матеріали або спробуй пізніше.",
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        catch (TaskCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return Problem(
                title: "Час очікування AI вичерпано",
                statusCode: StatusCodes.Status504GatewayTimeout);
        }
        catch (HttpRequestException)
        {
            return Problem(
                title: "Не вдалося підключитися до AI API",
                statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
