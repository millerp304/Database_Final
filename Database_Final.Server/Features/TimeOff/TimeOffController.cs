using Database_Final.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Database_Final.Server.Features.TimeOff;

[ApiController]
[Route("api/timeoff")]
public sealed class TimeOffController(
    ITimeOffService timeOffService,
    ICurrentUserAccessor currentUserAccessor) : ControllerBase
{
    [HttpGet("requests")]
    public async Task<ActionResult<IReadOnlyList<TimeOffRequestDto>>> GetRequests(
        [FromQuery] bool mine = false,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var currentUser = currentUserAccessor.GetRequiredCurrentUser();
        var items = await timeOffService.GetRequestsAsync(
            currentUser.UserId,
            currentUser.BusinessId,
            mine,
            status,
            cancellationToken);

        return Ok(items);
    }

    [HttpPost("requests")]
    public async Task<ActionResult<TimeOffRequestDto>> CreateRequest(
        [FromBody] CreateTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetRequiredCurrentUser();
        var created = await timeOffService.CreateRequestAsync(
            currentUser.UserId,
            currentUser.BusinessId,
            request,
            cancellationToken);

        return CreatedAtAction(nameof(GetRequests), new { mine = true }, created);
    }

    [HttpPatch("requests/{id:int}/approve")]
    public async Task<ActionResult<TimeOffRequestDto>> Approve([FromRoute] int id, CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetRequiredCurrentUser();
        var updated = await timeOffService.ApproveAsync(currentUser.UserId, currentUser.BusinessId, id, cancellationToken);

        return Ok(updated);
    }

    [HttpPatch("requests/{id:int}/reject")]
    public async Task<ActionResult<TimeOffRequestDto>> Reject([FromRoute] int id, CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetRequiredCurrentUser();
        var updated = await timeOffService.RejectAsync(currentUser.UserId, currentUser.BusinessId, id, cancellationToken);

        return Ok(updated);
    }

    [HttpPatch("requests/{id:int}/cancel")]
    public async Task<IActionResult> Cancel([FromRoute] int id, CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetRequiredCurrentUser();
        await timeOffService.CancelAsync(currentUser.UserId, currentUser.BusinessId, id, cancellationToken);

        return NoContent();
    }
}
