using AiLearningPlatform.Models.DTOs.Courses;
using AiLearningPlatform.Models.DTOs.Enrollments;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Authorize]
    public class EnrollmentsController : ControllerBase
    {
        private readonly IEnrollmentService _enrollmentService;

        public EnrollmentsController(
            IEnrollmentService enrollmentService)
        {
            _enrollmentService = enrollmentService;
        }

        [HttpPost("api/courses/{courseId:int}/enrollments")]
        public async Task<IActionResult> EnrollUser(
            int courseId,
            [FromBody] EnrollUserDto dto)
        {
            await _enrollmentService.EnrollUserAsync(courseId, dto);

            return NoContent();
        }

        [HttpGet("api/courses/{courseId:int}/enrollments")]
        public async Task<ActionResult<List<EnrollmentDto>>>
            GetCourseEnrollments(int courseId)
        {
            var result = await _enrollmentService
                .GetCourseEnrollmentsAsync(courseId);

            return Ok(result);
        }

        [HttpDelete(
            "api/courses/{courseId:int}/enrollments/{userId:int}")]
        public async Task<IActionResult> RemoveEnrollment(
            int courseId,
            int userId)
        {
            await _enrollmentService
                .RemoveEnrollmentAsync(courseId, userId);

            return NoContent();
        }

        [HttpGet("api/enrollments/my-courses")]
        public async Task<ActionResult<List<CourseDto>>>
            GetMyEnrolledCourses()
        {
            var result = await _enrollmentService
                .GetMyEnrolledCoursesAsync();

            return Ok(result);
        }
    }
}