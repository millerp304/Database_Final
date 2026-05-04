using Database_Final.Server.Features.Common;
using Database_Final.Server.Infrastructure;

namespace Database_Final.Server.Features.TimeOff;

public interface ITimeOffService
{
    Task<IReadOnlyList<TimeOffRequestDto>> GetRequestsAsync(
        int userId,
        int businessId,
        bool mine,
        string? status,
        CancellationToken cancellationToken);

    Task<TimeOffRequestDto> CreateRequestAsync(int userId, int businessId, CreateTimeOffRequest request, CancellationToken cancellationToken);

    Task<TimeOffRequestDto> ApproveAsync(int userId, int businessId, int requestId, CancellationToken cancellationToken);

    Task<TimeOffRequestDto> RejectAsync(int userId, int businessId, int requestId, CancellationToken cancellationToken);

    Task CancelAsync(int userId, int businessId, int requestId, CancellationToken cancellationToken);
}

public sealed class TimeOffService(
    ITimeOffRepository timeOffRepository,
    IPermissionRepository permissionRepository) : ITimeOffService
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "VACATION",
        "SICK",
        "PERSONAL",
        "UNPAID"
    };

    public async Task<IReadOnlyList<TimeOffRequestDto>> GetRequestsAsync(
        int userId,
        int businessId,
        bool mine,
        string? status,
        CancellationToken cancellationToken)
    {
        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            normalizedStatus = NormalizeStatus(status);
        }

        var canManage = await permissionRepository.UserHasManagerOrAdminRoleAsync(userId, businessId, cancellationToken);
        var effectiveMine = mine || !canManage;
        int? scopedUserId = effectiveMine ? userId : null;

        var records = await timeOffRepository.GetRequestsAsync(
            businessId,
            scopedUserId,
            normalizedStatus,
            cancellationToken);

        return records.Select(MapDto).ToList();
    }

    public async Task<TimeOffRequestDto> CreateRequestAsync(
        int userId,
        int businessId,
        CreateTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        ValidateCreateRequest(request);

        var ownsEmployment = await permissionRepository.EmploymentOwnedByUserAsync(
            request.EmploymentId,
            userId,
            businessId,
            cancellationToken);

        if (!ownsEmployment)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "EMPLOYMENT_FORBIDDEN", "You can only create time off requests for your own employment records.");
        }

        var employmentActive = await permissionRepository.EmploymentActiveInBusinessAsync(
            request.EmploymentId,
            businessId,
            cancellationToken);

        if (!employmentActive)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_EMPLOYMENT", "Employment must be active to request time off.");
        }

        var newId = await timeOffRepository.CreateRequestAsync(request, cancellationToken);
        var saved = await timeOffRepository.GetByIdAsync(newId, businessId, cancellationToken);
        if (saved is null)
        {
            throw new ApiException(StatusCodes.Status500InternalServerError, "TIMEOFF_SAVE_FAILED", "Failed to load the saved request.");
        }

        return MapDto(saved);
    }

    public Task<TimeOffRequestDto> ApproveAsync(int userId, int businessId, int requestId, CancellationToken cancellationToken) =>
        SetStatusAsync(userId, businessId, requestId, "APPROVED", cancellationToken);

    public Task<TimeOffRequestDto> RejectAsync(int userId, int businessId, int requestId, CancellationToken cancellationToken) =>
        SetStatusAsync(userId, businessId, requestId, "REJECTED", cancellationToken);

    public async Task CancelAsync(int userId, int businessId, int requestId, CancellationToken cancellationToken)
    {
        var ownsRequest = await permissionRepository.TimeOffRequestOwnedByUserAsync(
            requestId,
            userId,
            businessId,
            cancellationToken);

        if (!ownsRequest)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "REQUEST_FORBIDDEN", "You can only cancel your own requests.");
        }

        var request = await timeOffRepository.GetByIdAsync(requestId, businessId, cancellationToken);
        if (request is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "TIMEOFF_NOT_FOUND", "Time off request was not found.");
        }

        if (!request.Status.Equals("PENDING", StringComparison.OrdinalIgnoreCase))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "INVALID_STATE", "Only pending requests can be cancelled.");
        }

        await timeOffRepository.DeleteAsync(requestId, cancellationToken);
    }

    private async Task<TimeOffRequestDto> SetStatusAsync(
        int userId,
        int businessId,
        int requestId,
        string status,
        CancellationToken cancellationToken)
    {
        var canManage = await permissionRepository.UserHasManagerOrAdminRoleAsync(userId, businessId, cancellationToken);
        if (!canManage)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "INSUFFICIENT_ROLE", "Manager or admin access is required for this action.");
        }

        var existsInBusiness = await permissionRepository.TimeOffRequestInBusinessAsync(requestId, businessId, cancellationToken);
        if (!existsInBusiness)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "TIMEOFF_NOT_FOUND", "Time off request was not found.");
        }

        var request = await timeOffRepository.GetByIdAsync(requestId, businessId, cancellationToken);
        if (request is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "TIMEOFF_NOT_FOUND", "Time off request was not found.");
        }

        if (!request.Status.Equals("PENDING", StringComparison.OrdinalIgnoreCase))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "INVALID_STATE", "Only pending requests can be approved or rejected.");
        }

        await timeOffRepository.UpdateStatusAsync(requestId, status, cancellationToken);

        var updated = await timeOffRepository.GetByIdAsync(requestId, businessId, cancellationToken);
        if (updated is null)
        {
            throw new ApiException(StatusCodes.Status500InternalServerError, "TIMEOFF_SAVE_FAILED", "Failed to load the updated request.");
        }

        return MapDto(updated);
    }

    private static void ValidateCreateRequest(CreateTimeOffRequest request)
    {
        if (request.EmploymentId <= 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_EMPLOYMENT", "A valid employment id is required.");
        }

        if (request.EndDate < request.StartDate)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_RANGE", "End date must be on or after start date.");
        }

        if (!AllowedTypes.Contains(request.Type))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_TYPE", "Invalid time off request type.");
        }
    }

    private static string NormalizeStatus(string status)
    {
        if (status.Equals("PENDING", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("APPROVED", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("REJECTED", StringComparison.OrdinalIgnoreCase))
        {
            return status.ToUpperInvariant();
        }

        throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_STATUS", "Invalid request status filter.");
    }

    private static TimeOffRequestDto MapDto(TimeOffRequestRecord record) =>
        new(
            record.Id,
            record.EmploymentId,
            record.UserId,
            record.EmployeeName,
            record.DepartmentName,
            record.JobRoleName,
            record.StartDate,
            record.EndDate,
            record.Type,
            record.Status,
            record.Reason,
            new DateTimeOffset(record.CreatedAtUtc));
}
