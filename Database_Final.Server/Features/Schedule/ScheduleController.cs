using Database_Final.Server.Infrastructure;
using Database_Final.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Database_Final.Server.Features.Schedule;

[ApiController]
[Route("api/schedule")]
public sealed class ScheduleController(
    IScheduleService scheduleService,
    ICurrentUserAccessor currentUserAccessor) : ControllerBase
{
    [HttpGet("events")]
    public async Task<ActionResult<IReadOnlyList<ScheduleEventDto>>> GetEvents(
        [FromQuery] DateTimeOffset start,
        [FromQuery] DateTimeOffset end,
        [FromQuery] int? departmentId,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUser = currentUserAccessor.GetRequiredCurrentUser();
            var items = await scheduleService.GetEventsAsync(
                currentUser.UserId,
                currentUser.BusinessId,
                start,
                end,
                departmentId,
                cancellationToken);

            return Ok(items);
        }
        catch (ApiException exception)
        {
            return CreateErrorResult(exception);
        }
    }

    [HttpGet("employments")]
    public async Task<ActionResult<IReadOnlyList<EmploymentOptionDto>>> GetEmployments(CancellationToken cancellationToken)
    {
        try
        {
            var currentUser = currentUserAccessor.GetRequiredCurrentUser();
            var items = await scheduleService.GetTeamEmploymentsAsync(currentUser.UserId, currentUser.BusinessId, cancellationToken);

            return Ok(items);
        }
        catch (ApiException exception)
        {
            return CreateErrorResult(exception);
        }
    }

    [HttpPost("events")]
    public async Task<ActionResult<ScheduleEventDto>> CreateEvent([FromBody] UpsertScheduleEventRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var currentUser = currentUserAccessor.GetRequiredCurrentUser();
            var created = await scheduleService.CreateEventAsync(currentUser.UserId, currentUser.BusinessId, request, cancellationToken);

            return CreatedAtAction(nameof(GetEvents), new { start = created.StartDateTime, end = created.EndDateTime }, created);
        }
        catch (ApiException exception)
        {
            return CreateErrorResult(exception);
        }
    }

    [HttpPut("events/{id:int}")]
    public async Task<ActionResult<ScheduleEventDto>> UpdateEvent(
        [FromRoute] int id,
        [FromBody] UpsertScheduleEventRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUser = currentUserAccessor.GetRequiredCurrentUser();
            var updated = await scheduleService.UpdateEventAsync(currentUser.UserId, currentUser.BusinessId, id, request, cancellationToken);

            return Ok(updated);
        }
        catch (ApiException exception)
        {
            return CreateErrorResult(exception);
        }
    }

    [HttpDelete("events/{id:int}")]
    public async Task<IActionResult> DeleteEvent([FromRoute] int id, CancellationToken cancellationToken)
    {
        try
        {
            var currentUser = currentUserAccessor.GetRequiredCurrentUser();
            await scheduleService.CancelEventAsync(currentUser.UserId, currentUser.BusinessId, id, cancellationToken);

            return NoContent();
        }
        catch (ApiException exception)
        {
            return CreateErrorResult(exception);
        }
    }

    private static ObjectResult CreateErrorResult(ApiException exception) =>
        new(new
        {
            error = new
            {
                code = exception.Code,
                message = exception.Message,
                details = exception.Details
            }
        })
        {
            StatusCode = exception.StatusCode
        };
}
