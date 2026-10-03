using AiLearningPlatform.Models.DTOs.CourseInvitations;
using AiLearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AiLearningPlatform.Controllers
{
    [ApiController]
    [Authorize]
    public class CourseInvitationsController
        : ControllerBase
    {
        private readonly ICourseInvitationService
            _invitationService;

        public CourseInvitationsController(
            ICourseInvitationService invitationService)
        {
            _invitationService = invitationService;
        }

        [AllowAnonymous]
        [HttpGet("api/invitations/by-token/{token}")]
        public async Task<ActionResult<InvitationDetailsDto>>
    GetByToken(string token)
        {
            var result =
                await _invitationService
                    .GetByTokenAsync(token);

            return Ok(result);
        }

        [HttpPost(
            "api/courses/{courseId:int}/invitations")]
        public async Task<ActionResult<CourseInvitationDto>>
            Create(
                int courseId,
                [FromBody] CreateCourseInvitationDto dto)
        {
            var result =
                await _invitationService
                    .CreateAsync(courseId, dto);

            return Ok(result);
        }
        [HttpGet("api/courses/{courseId:int}/invitations")]
        public async Task<ActionResult<List<CourseInvitationDto>>>
    GetCourseInvitations(int courseId)
        {
            var result = await _invitationService
                .GetCourseInvitationsAsync(courseId);

            return Ok(result);
        }

        [HttpGet("api/invitations/my")]
        public async Task<ActionResult<List<CourseInvitationDto>>>
            GetMyInvitations()
        {
            var result = await _invitationService
                .GetMyInvitationsAsync();

            return Ok(result);
        }

        [HttpPost("api/invitations/{id:int}/accept")]
        public async Task<IActionResult> Accept(int id)
        {
            await _invitationService.AcceptAsync(id);

            return NoContent();
        }

        [HttpPost("api/invitations/{id:int}/decline")]
        public async Task<IActionResult> Decline(int id)
        {
            await _invitationService.DeclineAsync(id);

            return NoContent();
        }

        [HttpDelete(
            "api/courses/{courseId:int}/invitations/{invitationId:int}")]
        public async Task<IActionResult> Cancel(
            int courseId,
            int invitationId)
        {
            await _invitationService.CancelAsync(
                courseId,
                invitationId);

            return NoContent();
        }
    }
}