using AiLearningPlatform.Models.DTOs.LearningAnalytics;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/analytics")]
public sealed class LearningAnalyticsController : ControllerBase
{
    private readonly IStudentKnowledgeAnalyticsService
        _studentAnalytics;

    private readonly ICurrentUserService _currentUser;

    public LearningAnalyticsController(
        IStudentKnowledgeAnalyticsService studentAnalytics,
        ICurrentUserService currentUser)
    {
        _studentAnalytics = studentAnalytics;
        _currentUser = currentUser;
    }

    [HttpGet("me")]
    public async Task<ActionResult<StudentKnowledgeAnalyticsDto>>
        GetMyAnalytics(
            int courseId,
            CancellationToken cancellationToken)
    {
        var result = await _studentAnalytics.GetAsync(
            courseId,
            _currentUser.UserId,
            cancellationToken);

        return Ok(result);
    }
}