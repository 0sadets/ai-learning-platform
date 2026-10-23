
using System.Text.Json;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Models.DTOs.Ai;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/ai/generations")]
public sealed class AiGenerationController : ControllerBase
{
    private readonly IAiGenerationJobService _jobService;
    private readonly ILogger<AiGenerationController> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public AiGenerationController(
        IAiGenerationJobService jobService,
        ILogger<AiGenerationController> logger)
    {
        _jobService = jobService;
        _logger = logger;
    }

    // =============================================
    // POST: створення фонового завдання
    // =============================================

    [HttpPost]
    [ProducesResponseType(
        typeof(AiGenerationJobStatusDto),
        StatusCodes.Status202Accepted)]
    public async Task<ActionResult<AiGenerationJobStatusDto>>
        Create(
            [FromRoute] int courseId,
            [FromBody] AiTestGenerationRequestDto request,
            CancellationToken cancellationToken)
    {
        var job = await _jobService.CreateAsync(
            courseId,
            request,
            cancellationToken);

        _logger.LogInformation(
            "AI generation job created: " +
            "JobId={JobId}, CourseId={CourseId}, " +
            "Requested={Requested}",
            job.Id,
            job.CourseId,
            job.RequestedQuestionsCount);

        return AcceptedAtAction(
            nameof(GetStatus),
            new
            {
                courseId,
                jobId = job.Id
            },
            AiGenerationJobStatusDto.FromEntity(job));
    }

    // =============================================
    // GET: статус та прогрес генерації
    // =============================================

    [HttpGet("{jobId:guid}")]
    [ProducesResponseType(
        typeof(AiGenerationJobStatusDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<AiGenerationJobStatusDto>>
        GetStatus(
            [FromRoute] int courseId,
            [FromRoute] Guid jobId,
            CancellationToken cancellationToken)
    {
        var job = await _jobService.GetAsync(
            courseId,
            jobId,
            cancellationToken);

        if (job == null)
        {
            return NotFound(new
            {
                message = "Завдання генерації не знайдено."
            });
        }

        return Ok(AiGenerationJobStatusDto.FromEntity(job));
    }

    // =============================================
    // GET: результат генерації
    // =============================================

    [HttpGet("{jobId:guid}/result")]
    [ProducesResponseType(
        typeof(AiTestGenerationResultDto),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> GetResult(
        [FromRoute] int courseId,
        [FromRoute] Guid jobId,
        CancellationToken cancellationToken)
    {
        var job = await _jobService.GetAsync(
            courseId,
            jobId,
            cancellationToken);

        if (job == null)
        {
            return NotFound(new
            {
                message = "Завдання генерації не знайдено."
            });
        }

        // Поки worker працює, результат
        // вважаємо попереднім, не фінальним.
        if (job.Status is
            AiGenerationJobStatus.Pending or
            AiGenerationJobStatus.Processing)
        {
            return AcceptedAtAction(
                nameof(GetStatus),
                new { courseId, jobId },
                new
                {
                    message = "Генерація ще триває.",
                    jobId,
                    status = job.Status.ToString(),
                    generatedQuestionsCount =
                        job.GeneratedQuestionsCount,
                    requestedQuestionsCount =
                        job.RequestedQuestionsCount
                });
        }

        // Для Failed / Cancelled без питань
        // готового результату немає.
        if (job.GeneratedQuestionsCount == 0 ||
            string.IsNullOrWhiteSpace(job.ResultJson))
        {
            return Conflict(new
            {
                message = job.Status ==
                    AiGenerationJobStatus.Cancelled
                        ? "Генерацію скасовано."
                        : "Готові питання відсутні.",

                status = job.Status.ToString()
            });
        }

        AiTestGenerationResultDto? result;

        try
        {
            result = JsonSerializer.Deserialize<
                AiTestGenerationResultDto>(
                job.ResultJson,
                JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Failed to deserialize AI result. " +
                "JobId={JobId}",
                jobId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message =
                        "Не вдалося прочитати результат генерації."
                });
        }

        if (result == null)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message =
                        "Результат генерації має некоректний формат."
                });
        }

        return Ok(result);
    }

    // =============================================
    // POST: скасування генерації
    // =============================================

    [HttpPost("{jobId:guid}/cancel")]
    [ProducesResponseType(
        typeof(AiGenerationJobStatusDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<AiGenerationJobStatusDto>>
        Cancel(
            [FromRoute] int courseId,
            [FromRoute] Guid jobId,
            CancellationToken cancellationToken)
    {
        var job = await _jobService.CancelAsync(
            courseId,
            jobId,
            cancellationToken);

        if (job == null)
        {
            return NotFound(new
            {
                message = "Завдання генерації не знайдено."
            });
        }

        return Ok(AiGenerationJobStatusDto.FromEntity(job));
    }
}
