
using AiLearningPlatform.Infrastructure.Repositories.Interfaces;
using AiLearningPlatform.Models.Domain.Entities;
using AiLearningPlatform.Models.Domain.Enums;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/materials/{materialId:int}/snapshot")]
public sealed class CourseMaterialSnapshotController
    : ControllerBase
{
    private readonly IRepository<CourseMaterial> _materialRepository;
    private readonly ICourseAccessService _courseAccess;
    private readonly ICourseMaterialContentExtractor _extractor;

    public CourseMaterialSnapshotController(
        IRepository<CourseMaterial> materialRepository,
        ICourseAccessService courseAccess,
        ICourseMaterialContentExtractor extractor)
    {
        _materialRepository = materialRepository;
        _courseAccess = courseAccess;
        _extractor = extractor;
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        int courseId,
        int materialId,
        CancellationToken cancellationToken)
    {
        await _courseAccess.GetOwnedAsync(courseId);

        var material = await _materialRepository
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == materialId &&
                     x.CourseId == courseId,
                cancellationToken);

        if (material == null)
        {
            return NotFound("Матеріал не знайдено.");
        }

        if (material.Type != CourseMaterialType.Link)
        {
            return BadRequest(
                "Оновлення доступне лише для " +
                "матеріалів типу Link.");
        }

        await _extractor.RefreshLinkSnapshotAsync(
            material,
            cancellationToken);

        return NoContent();
    }
}
