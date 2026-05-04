using Database_Final.Server.Features.Common;
using Database_Final.Server.Infrastructure;
using Database_Final.Server.Security;
using Microsoft.AspNetCore.Mvc;

namespace Database_Final.Server.Features.Reports;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController(
    IReportsRepository reportsRepository,
    IPermissionRepository permissionRepository,
    ICurrentUserAccessor currentUserAccessor) : ControllerBase
{
    // GET /api/reports/weekly-hours?start=2025-04-28T00:00:00Z&end=2025-05-05T00:00:00Z
    [HttpGet("weekly-hours")]
    public async Task<ActionResult<IReadOnlyList<WeeklyHoursSummaryDto>>> GetWeeklyHours(
        [FromQuery] DateTimeOffset start,
        [FromQuery] DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        var user = currentUserAccessor.GetRequiredCurrentUser();
        await EnsureManagerAsync(user.UserId, user.BusinessId, cancellationToken);

        if (end <= start)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_RANGE", "end must be after start.");
        }

        var results = await reportsRepository.GetWeeklyHoursSummaryAsync(
            user.BusinessId, start.UtcDateTime, end.UtcDateTime, cancellationToken);

        return Ok(results);
    }

    // GET /api/reports/unscheduled?from=2025-04-28T00:00:00Z&to=2025-05-05T00:00:00Z
    [HttpGet("unscheduled")]
    public async Task<ActionResult<IReadOnlyList<UnscheduledEmployeeDto>>> GetUnscheduled(
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var user = currentUserAccessor.GetRequiredCurrentUser();
        await EnsureManagerAsync(user.UserId, user.BusinessId, cancellationToken);

        if (to <= from)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_RANGE", "to must be after from.");
        }

        var results = await reportsRepository.GetUnscheduledEmployeesAsync(
            user.BusinessId, from.UtcDateTime, to.UtcDateTime, cancellationToken);

        return Ok(results);
    }

    // GET /api/reports/timeoff-conflicts
    [HttpGet("timeoff-conflicts")]
    public async Task<ActionResult<IReadOnlyList<ConflictingTimeOffDto>>> GetTimeOffConflicts(
        CancellationToken cancellationToken)
    {
        var user = currentUserAccessor.GetRequiredCurrentUser();
        await EnsureManagerAsync(user.UserId, user.BusinessId, cancellationToken);

        var results = await reportsRepository.GetConflictingTimeOffRequestsAsync(
            user.BusinessId, cancellationToken);

        return Ok(results);
    }

    // GET /api/reports/coverage?start=2025-04-28T00:00:00Z&end=2025-05-05T00:00:00Z
    [HttpGet("coverage")]
    public async Task<ActionResult<IReadOnlyList<DepartmentCoverageDto>>> GetCoverage(
        [FromQuery] DateTimeOffset start,
        [FromQuery] DateTimeOffset end,
        CancellationToken cancellationToken)
    {
        var user = currentUserAccessor.GetRequiredCurrentUser();
        await EnsureManagerAsync(user.UserId, user.BusinessId, cancellationToken);

        if (end <= start)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_RANGE", "end must be after start.");
        }

        var results = await reportsRepository.GetDepartmentCoverageAsync(
            user.BusinessId, start.UtcDateTime, end.UtcDateTime, cancellationToken);

        return Ok(results);
    }

    // GET /api/reports/timeoff-summary
    [HttpGet("timeoff-summary")]
    public async Task<ActionResult<IReadOnlyList<TimeOffSummaryDto>>> GetTimeOffSummary(
        CancellationToken cancellationToken)
    {
        var user = currentUserAccessor.GetRequiredCurrentUser();
        await EnsureManagerAsync(user.UserId, user.BusinessId, cancellationToken);

        var results = await reportsRepository.GetTimeOffSummaryAsync(
            user.BusinessId, cancellationToken);

        return Ok(results);
    }

    private async Task EnsureManagerAsync(int userId, int businessId, CancellationToken cancellationToken)
    {
        var isManager = await permissionRepository.UserHasManagerOrAdminRoleAsync(userId, businessId, cancellationToken);
        if (!isManager)
        {
            throw new ApiException(
                StatusCodes.Status403Forbidden,
                "INSUFFICIENT_ROLE",
                "Manager or admin access is required for reports.");
        }
    }
}
