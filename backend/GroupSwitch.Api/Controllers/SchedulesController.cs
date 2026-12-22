using GroupSwitch.Api.Mapping;
using GroupSwitch.Api.Security;
using GroupSwitch.Business.Scraping.Interfaces;
using GroupSwitch.Business.Scraping.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using GroupSwitch.Api.Dto.Schedules;

namespace GroupSwitch.Api.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SchedulesController : ControllerBase
    {
        private const string BlankGroupMessage = "The group parameter is required.";

        private readonly IScheduleQueryService _scheduleQueryService;
        private readonly ScheduleDtoMapper _scheduleDtoMapper;

        public SchedulesController(IScheduleQueryService scheduleQueryService, ScheduleDtoMapper scheduleDtoMapper)
        {
            _scheduleQueryService = scheduleQueryService;
            _scheduleDtoMapper = scheduleDtoMapper;
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ScheduleDto))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
        public async Task<IActionResult> GetSchedule( [FromQuery] string? group, [FromQuery] int? firstWeek, [FromQuery] int? lastWeek,CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(group))
            {
                return BadRequest(BlankGroupMessage);
            }

            if (!await CanReadGroupAsync(group, cancellationToken))
            {
                return Forbid();
            }

            try
            {
                var overview = await _scheduleQueryService.GetScheduleAsync(group, firstWeek, lastWeek, cancellationToken);

                return Ok(_scheduleDtoMapper.ToDto(overview));
            }
            catch (InvalidWeekRangeException exception)
            {
                return BadRequest(exception.Message);
            }
            catch (UnknownGroupException exception)
            {
                return NotFound(exception.Message);
            }
        }

        // Admins read any group; a student only reads a group they are assigned to (identity comes from the JWT).
        private async Task<bool> CanReadGroupAsync(string groupName, CancellationToken cancellationToken)
        {
            if (User.IsInRole(Roles.Admin))
            {
                return true;
            }

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return false;
            }

            return await _scheduleQueryService.IsBlockOfStudentAsync(userId, groupName, cancellationToken);
        }
    }
}
