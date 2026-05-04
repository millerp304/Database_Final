using Database_Final.Server.Features.Common;
using Database_Final.Server.Infrastructure;

namespace Database_Final.Server.Features.Schedule;

public interface IScheduleService
{
    Task<IReadOnlyList<ScheduleEventDto>> GetEventsAsync(
        int userId,
        int businessId,
        DateTimeOffset start,
        DateTimeOffset end,
        int? departmentId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EmploymentOptionDto>> GetTeamEmploymentsAsync(int userId, int businessId, CancellationToken cancellationToken);

    Task<ScheduleEventDto> CreateEventAsync(int userId, int businessId, UpsertScheduleEventRequest request, CancellationToken cancellationToken);

    Task<ScheduleEventDto> UpdateEventAsync(int userId, int businessId, int id, UpsertScheduleEventRequest request, CancellationToken cancellationToken);

    Task CancelEventAsync(int userId, int businessId, int id, CancellationToken cancellationToken);
}

public sealed class ScheduleService(
    IScheduleRepository scheduleRepository,
    IPermissionRepository permissionRepository) : IScheduleService
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SHIFT",
        "PTO",
        "SICK",
        "HOLIDAY"
    };

    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "SCHEDULED",
        "COMPLETED",
        "CANCELLED"
    };

    private static readonly HashSet<string> AllowedSources = new(StringComparer.OrdinalIgnoreCase)
    {
        "MANUAL",
        "TEMPLATE"
    };

    public async Task<IReadOnlyList<ScheduleEventDto>> GetEventsAsync(
        int userId,
        int businessId,
        DateTimeOffset start,
        DateTimeOffset end,
        int? departmentId,
        CancellationToken cancellationToken)
    {
        ValidateDateRange(start, end);

        var canManage = await permissionRepository.UserHasManagerOrAdminRoleAsync(userId, businessId, cancellationToken);
        var records = await scheduleRepository.GetEventsAsync(
            businessId,
            userId,
            canManage,
            start.UtcDateTime,
            end.UtcDateTime,
            departmentId,
            cancellationToken);

        return records.Select(MapDto).ToList();
    }

    public async Task<IReadOnlyList<EmploymentOptionDto>> GetTeamEmploymentsAsync(int userId, int businessId, CancellationToken cancellationToken)
    {
        await EnsureManagerPermissionsAsync(userId, businessId, cancellationToken);

        var records = await scheduleRepository.GetTeamEmploymentsAsync(businessId, cancellationToken);
        return records
            .Select(
                item =>
                    new EmploymentOptionDto(
                        item.EmploymentId,
                        item.UserId,
                        item.EmployeeName,
                        item.DepartmentName,
                        item.JobRoleName,
                        item.Status))
            .ToList();
    }

    public async Task<ScheduleEventDto> CreateEventAsync(
        int userId,
        int businessId,
        UpsertScheduleEventRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureManagerPermissionsAsync(userId, businessId, cancellationToken);
        ValidateRequest(request);

        await EnsureEmploymentActiveAsync(request.EmploymentId, businessId, cancellationToken);

        await EnsureNoConflictsAsync(
            request.EmploymentId,
            request.StartDateTime.UtcDateTime,
            request.EndDateTime.UtcDateTime,
            null,
            cancellationToken);

        var newId = await scheduleRepository.CreateEventAsync(request, cancellationToken);
        var saved = await scheduleRepository.GetEventByIdAsync(newId, businessId, cancellationToken);

        if (saved is null)
        {
            throw new ApiException(StatusCodes.Status500InternalServerError, "SCHEDULE_SAVE_FAILED", "Failed to load the saved schedule event.");
        }

        return MapDto(saved);
    }

    public async Task<ScheduleEventDto> UpdateEventAsync(
        int userId,
        int businessId,
        int id,
        UpsertScheduleEventRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureManagerPermissionsAsync(userId, businessId, cancellationToken);
        ValidateRequest(request);

        var existing = await scheduleRepository.GetEventByIdAsync(id, businessId, cancellationToken);
        if (existing is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "SCHEDULE_EVENT_NOT_FOUND", "Schedule event was not found.");
        }

        await EnsureEmploymentActiveAsync(request.EmploymentId, businessId, cancellationToken);

        await EnsureNoConflictsAsync(
            request.EmploymentId,
            request.StartDateTime.UtcDateTime,
            request.EndDateTime.UtcDateTime,
            id,
            cancellationToken);

        await scheduleRepository.UpdateEventAsync(id, request, cancellationToken);

        var saved = await scheduleRepository.GetEventByIdAsync(id, businessId, cancellationToken);
        if (saved is null)
        {
            throw new ApiException(StatusCodes.Status500InternalServerError, "SCHEDULE_SAVE_FAILED", "Failed to load the updated schedule event.");
        }

        return MapDto(saved);
    }

    public async Task CancelEventAsync(int userId, int businessId, int id, CancellationToken cancellationToken)
    {
        await EnsureManagerPermissionsAsync(userId, businessId, cancellationToken);

        var exists = await permissionRepository.ScheduleEventInBusinessAsync(id, businessId, cancellationToken);
        if (!exists)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "SCHEDULE_EVENT_NOT_FOUND", "Schedule event was not found.");
        }

        await scheduleRepository.CancelEventAsync(id, cancellationToken);
    }

    private async Task EnsureManagerPermissionsAsync(int userId, int businessId, CancellationToken cancellationToken)
    {
        var canManage = await permissionRepository.UserHasManagerOrAdminRoleAsync(userId, businessId, cancellationToken);
        if (!canManage)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "INSUFFICIENT_ROLE", "Manager or admin access is required for this action.");
        }
    }

    private async Task EnsureEmploymentActiveAsync(int employmentId, int businessId, CancellationToken cancellationToken)
    {
        var active = await permissionRepository.EmploymentActiveInBusinessAsync(employmentId, businessId, cancellationToken);
        if (!active)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_EMPLOYMENT", "Employment must be active and part of this business.");
        }
    }

    private async Task EnsureNoConflictsAsync(
        int employmentId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeEventId,
        CancellationToken cancellationToken)
    {
        var hasOverlap = await scheduleRepository.HasOverlappingShiftAsync(
            employmentId,
            startUtc,
            endUtc,
            excludeEventId,
            cancellationToken);

        if (hasOverlap)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "SHIFT_OVERLAP", "This shift overlaps an existing schedule event.");
        }

        var hasTimeOffConflict = await scheduleRepository.HasApprovedTimeOffConflictAsync(
            employmentId,
            startUtc,
            endUtc,
            cancellationToken);

        if (hasTimeOffConflict)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "TIMEOFF_CONFLICT", "This shift conflicts with approved time off.");
        }
    }

    private static void ValidateDateRange(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_RANGE", "End datetime must be after start datetime.");
        }
    }

    private static void ValidateRequest(UpsertScheduleEventRequest request)
    {
        if (request.EmploymentId <= 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_EMPLOYMENT", "A valid employment id is required.");
        }

        ValidateDateRange(request.StartDateTime, request.EndDateTime);

        if (!AllowedTypes.Contains(request.Type))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_TYPE", "Invalid schedule event type.");
        }

        if (!AllowedStatuses.Contains(request.Status))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_STATUS", "Invalid schedule event status.");
        }

        if (!AllowedSources.Contains(request.Source))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_SOURCE", "Invalid schedule event source.");
        }
    }

    private static ScheduleEventDto MapDto(ScheduleEventRecord record) =>
        new(
            record.Id,
            record.EmploymentId,
            record.UserId,
            record.EmployeeName,
            record.DepartmentName,
            record.JobRoleName,
            new DateTimeOffset(record.StartDateTimeUtc),
            new DateTimeOffset(record.EndDateTimeUtc),
            record.Type,
            record.Status,
            record.Source,
            record.Notes);
}
