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


        //автор бачить учасників
        [HttpGet("api/courses/{courseId:int}/enrollments")]
        public async Task<ActionResult<List<EnrollmentDto>>>
            GetCourseEnrollments(int courseId)
        {
            var result = await _enrollmentService
                .GetCourseEnrollmentsAsync(courseId);

            return Ok(result);
        }
        // автор видаляє учасника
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
        // студент бачить свої курси
        //Повертає всі курси, учасником яких є поточний користувач.
        [HttpGet("api/enrollments/my-courses")]
        public async Task<ActionResult<List<CourseDto>>>
            GetMyEnrolledCourses()
        {
            var result = await _enrollmentService
                .GetMyEnrolledCoursesAsync();

            return Ok(result);
        }
        //самостійний вступ у Public
        [HttpPost("api/courses/{courseId:int}/join")]
        public async Task<IActionResult> JoinPublicCourse(
    int courseId)
        {
            await _enrollmentService
                .JoinPublicCourseAsync(courseId);

            return NoContent();
        }
        //самостійний вихід із Public
        [HttpPost("api/courses/{courseId:int}/leave")]
        public async Task<IActionResult> LeavePublicCourse(
            int courseId)
        {
            await _enrollmentService
                .LeavePublicCourseAsync(courseId);

            return NoContent();
        }


    }
}