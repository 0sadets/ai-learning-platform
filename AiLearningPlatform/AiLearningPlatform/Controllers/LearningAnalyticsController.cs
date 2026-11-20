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
    private readonly IStudentKnowledgeAnalyticsService _studentAnalytics;
    private readonly ITeacherKnowledgeAnalyticsService _teacherAnalytics;
    private readonly ICurrentUserService _currentUser;

    public LearningAnalyticsController(
        IStudentKnowledgeAnalyticsService studentAnalytics,
        ITeacherKnowledgeAnalyticsService teacherAnalytics,
        ICurrentUserService currentUser)
    {
        _studentAnalytics = studentAnalytics;
        _teacherAnalytics = teacherAnalytics;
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

    [HttpGet("overview")]
    public async Task<ActionResult<TeacherKnowledgeAnalyticsDto>>
        GetOverview(
            int courseId,
            CancellationToken cancellationToken)
    {
        var result = await _teacherAnalytics.GetOverviewAsync(
            courseId,
            _currentUser.UserId,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("students/{studentId:int}")]
    public async Task<ActionResult<StudentKnowledgeAnalyticsDto>>
        GetStudentAnalytics(
            int courseId,
            int studentId,
            CancellationToken cancellationToken)
    {
        var result = await _teacherAnalytics.GetStudentAsync(
            courseId,
            studentId,
            _currentUser.UserId,
            cancellationToken);

        return Ok(result);
    }
}