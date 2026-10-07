using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Services.Implementations;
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
        private readonly ICurrentUserService _currentUserService;
        public CoursesController(ICourseService courseService, ICurrentUserService currentUserService)
        {
            _courseService = courseService;
            _currentUserService = currentUserService;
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
        [HttpGet("all-public")]
        public async Task<ActionResult<List<CourseDto>>> GetPublicAsync()
        {
            var result = await _courseService.GetPublicCoursesAsync();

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

        [HttpPut("{courseId:int}/image")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<CourseImageDto>> UploadImage(
            int courseId,
            IFormFile file)
        {
            var currentUserId = _currentUserService.UserId;

            var result = await _courseService.UploadImageAsync(
                courseId,
                file,
                currentUserId);

            return Ok(result);
        }
        [HttpDelete("{courseId:int}/image")]
        public async Task<IActionResult> DeleteImage(int courseId)
        {
            var currentUserId = _currentUserService.UserId;

            await _courseService.DeleteImageAsync(
                courseId,
                currentUserId);

            return NoContent();
        }
    }
}