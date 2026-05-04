namespace Database_Final.Server.Features.TimeOff;

public sealed class CreateTimeOffRequest
{
    public int EmploymentId { get; init; }

    public DateOnly StartDate { get; init; }

    public DateOnly EndDate { get; init; }

    public string Type { get; init; } = "VACATION";

    public string? Reason { get; init; }
}

public sealed record TimeOffRequestDto(
    int Id,
    int EmploymentId,
    int UserId,
    string EmployeeName,
    string DepartmentName,
    string JobRoleName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Type,
    string Status,
    string? Reason,
    DateTimeOffset CreatedAtUtc);

public sealed record TimeOffRequestRecord(
    int Id,
    int EmploymentId,
    int UserId,
    string EmployeeName,
    string DepartmentName,
    string JobRoleName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Type,
    string Status,
    string? Reason,
    DateTime CreatedAtUtc);
