using AiLearningPlatform.Models.DTOs.CourseMaterials;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Route("api/courses/{courseId:int}/materials")]
    [Authorize]
    public class CourseMaterialsController : ControllerBase
    {
        private readonly ICourseMaterialService _materialService;

        public CourseMaterialsController(
            ICourseMaterialService materialService)
        {
            _materialService = materialService;
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<CourseMaterialDto>> Create(
            int courseId,
            [FromForm] CreateCourseMaterialDto dto)
        {
            var result =
                await _materialService.CreateAsync(
                    courseId,
                    dto);

            return Ok(result);
        }
        [HttpGet]
        public async Task<ActionResult<List<CourseMaterialDto>>> GetByCourseId(
            int courseId)
        {
            var materials =
                await _materialService.GetByCourseIdAsync(
                    courseId);

            return Ok(materials);
        }
        [HttpDelete("{materialId:int}")]
        public async Task<IActionResult> Delete(
            int courseId,
            int materialId)
        {
            await _materialService.DeleteAsync(
                courseId,
                materialId);

            return NoContent();
        }

        [HttpPut("{materialId:int}")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<CourseMaterialDto>> Update(
            int courseId,
            int materialId,
            [FromForm] UpdateCourseMaterialDto dto)
        {
            var result =
                await _materialService.UpdateAsync(
                    courseId,
                    materialId,
                    dto);

            return Ok(result);
        }
    }
}
