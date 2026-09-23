using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Route("api/courses")]
    [Authorize]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _courseService;

        public CoursesController(ICourseService courseService)
        {
            _courseService = courseService;
        }

        [HttpPost]
        public async Task<ActionResult<CourseDto>> Create(
            [FromBody] CreateCourseDto dto)
        {
            var result = await _courseService.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = result.Id },
                result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CourseDto>> GetById(int id)
        {
            var result = await _courseService.GetByIdAsync(id);

            return Ok(result);
        }

        [HttpGet("my")]
        public async Task<ActionResult<List<CourseDto>>> GetMyCourses()
        {
            var result = await _courseService.GetMyCoursesAsync();

            return Ok(result);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<CourseDto>> Update(
            int id,
            [FromBody] UpdateCourseDto dto)
        {
            var result = await _courseService.UpdateAsync(id, dto);

            return Ok(result);
        }

        [HttpPost("{id:int}/archive")]
        public async Task<IActionResult> Archive(int id)
        {
            await _courseService.ArchiveAsync(id);

            return NoContent();
        }

        [HttpPost("{id:int}/restore")]
        public async Task<IActionResult> Restore(int id)
        {
            await _courseService.RestoreAsync(id);

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _courseService.DeleteAsync(id);

            return NoContent();
        }// test
    }
}