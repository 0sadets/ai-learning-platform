using AiLearningPlatform.Models.DTOs.KnowledgeGraph;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/knowledge-graph")]
public sealed class KnowledgeGraphController : ControllerBase
{
    private readonly IKnowledgeGraphGenerationService _service;

    private readonly IKnowledgeGraphService _knowledgeGraphService;
    private readonly IKnowledgeTopicGenerationService _topicGenerationService;
    private readonly IKnowledgeTopicService _topicService;
    private readonly IKnowledgeGraphRelationEnrichmentService _relationEnrichmentService;
    private readonly IKnowledgeGraphEditingService _editingService;
    private readonly IKnowledgeGraphSourceStateService _sourceStateService;

    public KnowledgeGraphController(
        IKnowledgeGraphGenerationService service, 
        IKnowledgeGraphService knowledgeGraphService,
        IKnowledgeTopicGenerationService topicGenerationService,
        IKnowledgeTopicService topicService,
        IKnowledgeGraphRelationEnrichmentService relationEnrichmentService,
        IKnowledgeGraphEditingService editingService,
        IKnowledgeGraphSourceStateService sourceStateService)
    {
        _service = service;
        _knowledgeGraphService = knowledgeGraphService;
        _topicGenerationService = topicGenerationService;
        _topicService = topicService;
        _relationEnrichmentService = relationEnrichmentService;
        _editingService = editingService;
        _sourceStateService = sourceStateService;
    }

    [HttpGet("source-status")]
    public async Task<ActionResult<KnowledgeGraphSourceStatusDto>>
    GetSourceStatus(
        int courseId,
        CancellationToken cancellationToken)
    {
        return Ok(await _sourceStateService.GetStatusAsync(
            courseId, cancellationToken));
    }

    [HttpPost("concepts")]
    public async Task<IActionResult> CreateConcept(
        int courseId,
        [FromBody] CreateKnowledgeConceptDto request,
        CancellationToken cancellationToken)
    {
        var id = await _editingService.CreateConceptAsync(
            courseId, request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpPut("concepts/{conceptId:int}")]
    public async Task<IActionResult> UpdateConcept(
        int courseId,
        int conceptId,
        [FromBody] UpdateKnowledgeConceptDto request,
        CancellationToken cancellationToken)
    {
        await _editingService.UpdateConceptAsync(
            courseId, conceptId, request, cancellationToken);

        return NoContent();
    }

    [HttpDelete("concepts/{conceptId:int}")]
    public async Task<IActionResult> DeleteConcept(
        int courseId,
        int conceptId,
        CancellationToken cancellationToken)
    {
        await _editingService.DeleteConceptAsync(
            courseId, conceptId, cancellationToken);

        return NoContent();
    }

    [HttpPost("relations")]
    public async Task<IActionResult> CreateRelation(
        int courseId,
        [FromBody] CreateKnowledgeRelationDto request,
        CancellationToken cancellationToken)
    {
        var id = await _editingService.CreateRelationAsync(
            courseId, request, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { id });
    }

    [HttpPut("relations/{relationId:int}")]
    public async Task<IActionResult> UpdateRelation(
        int courseId,
        int relationId,
        [FromBody] UpdateKnowledgeRelationDto request,
        CancellationToken cancellationToken)
    {
        await _editingService.UpdateRelationAsync(
            courseId, relationId, request, cancellationToken);

        return NoContent();
    }

    [HttpDelete("relations/{relationId:int}")]
    public async Task<IActionResult> DeleteRelation(
        int courseId,
        int relationId,
        CancellationToken cancellationToken)
    {
        await _editingService.DeleteRelationAsync(
            courseId, relationId, cancellationToken);

        return NoContent();
    }


    [HttpPost("relations/enrich")]
    public async Task<ActionResult<KnowledgeRelationEnrichmentResultDto>>
        EnrichRelations(
            [FromRoute] int courseId,
            CancellationToken cancellationToken)
    {
        var result = await _relationEnrichmentService.EnrichAsync(
            courseId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPut("topics/{topicId:int}")]
    public async Task<ActionResult<KnowledgeTopicDto>> UpdateTopic(
        [FromRoute] int courseId,
        [FromRoute] int topicId,
        [FromBody] UpdateKnowledgeTopicDto request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.UpdateAsync(
            courseId,
            topicId,
            request,
            cancellationToken);

        return Ok(result);
    }


    [HttpPost("topics")]
    public async Task<ActionResult<KnowledgeTopicDto>> CreateTopic(
        [FromRoute] int courseId,
        [FromBody] CreateKnowledgeTopicDto request,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.CreateAsync(
            courseId,
            request,
            cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            result);
    }

    [HttpGet("topics")]
    public async Task<ActionResult<CourseKnowledgeTopicsDto>> GetTopics(
        int courseId,
        CancellationToken cancellationToken)
    {
        var result = await _topicService.GetByCourseIdAsync(
            courseId,
            cancellationToken);

        return Ok(result);
    }

    [HttpDelete("topics/{topicId:int}")]
    public async Task<IActionResult> DeleteTopic(
        [FromRoute] int courseId,
        [FromRoute] int topicId,
        [FromQuery] int? transferToTopicId,
        CancellationToken cancellationToken)
    {
        await _topicService.DeleteAsync(
            courseId,
            topicId,
            transferToTopicId,
            cancellationToken);

        return NoContent();
    }



    [HttpPost("topics/generate")]
    public async Task<ActionResult<KnowledgeTopicGenerationResultDto>>
        GenerateTopics(
            [FromRoute] int courseId,
            [FromQuery] bool overwriteManualChanges,
            CancellationToken cancellationToken)
    {
        var result = await _topicGenerationService.GenerateAsync(
            courseId,
            overwriteManualChanges,
            cancellationToken);

        return Ok(result);
    }


    [HttpGet]
    public async Task<ActionResult<CourseKnowledgeGraphDto>> Get(
        int courseId,
        CancellationToken cancellationToken)
    {
        var graph = await _knowledgeGraphService.GetByCourseIdAsync(
            courseId,
            cancellationToken);

        return Ok(graph);
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(
        int courseId,
        CancellationToken cancellationToken)
    {
        await _knowledgeGraphService.DeleteAsync(
            courseId,
            cancellationToken);

        return NoContent();
    }

    [HttpPost("generate")]
    [ProducesResponseType(
        typeof(KnowledgeGraphGenerationResultDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<KnowledgeGraphGenerationResultDto>>
        Generate(
            int courseId,
            [FromBody] GenerateKnowledgeGraphDto request,
            CancellationToken cancellationToken)
    {
        var result = await _service.GenerateAsync(
            courseId,
            request,
            cancellationToken);

        return Ok(result);
    }
}
