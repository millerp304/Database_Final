namespace Database_Final.Server.Features.Schedule;

public sealed record ScheduleEventDto(
    int Id,
    int EmploymentId,
    int UserId,
    string EmployeeName,
    string DepartmentName,
    string JobRoleName,
    DateTimeOffset StartDateTime,
    DateTimeOffset EndDateTime,
    string Type,
    string Status,
    string Source,
    string? Notes);

public sealed class UpsertScheduleEventRequest
{
    public int EmploymentId { get; init; }

    public DateTimeOffset StartDateTime { get; init; }

    public DateTimeOffset EndDateTime { get; init; }

    public string Type { get; init; } = "SHIFT";

    public string Status { get; init; } = "SCHEDULED";

    public string Source { get; init; } = "MANUAL";

    public string? Notes { get; init; }
}

public sealed record EmploymentOptionDto(
    int EmploymentId,
    int UserId,
    string EmployeeName,
    string DepartmentName,
    string JobRoleName,
    string Status);

public sealed record ScheduleEventRecord(
    int Id,
    int EmploymentId,
    int UserId,
    string EmployeeName,
    string DepartmentName,
    string JobRoleName,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    string Type,
    string Status,
    string Source,
    string? Notes);

public sealed record EmploymentOptionRecord(
    int EmploymentId,
    int UserId,
    string EmployeeName,
    string DepartmentName,
    string JobRoleName,
    string Status);
