namespace Database_Final.Server.Features.Reports;

public sealed record WeeklyHoursSummaryDto(
    int UserId,
    string EmployeeName,
    string Department,
    string JobRole,
    int ShiftCount,
    decimal TotalHours);

public sealed record UnscheduledEmployeeDto(
    int UserId,
    string EmployeeName,
    int EmploymentId,
    string Department,
    string JobRole);

public sealed record ConflictingTimeOffDto(
    int RequestId,
    string EmployeeName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Type,
    string Department);

public sealed record DepartmentCoverageDto(
    int DepartmentId,
    string DepartmentName,
    int ActiveEmployeeCount,
    int TotalShifts,
    decimal TotalHours);

public sealed record TimeOffSummaryDto(
    string Type,
    int PendingCount,
    int ApprovedCount,
    int RejectedCount,
    int CancelledCount,
    int Total);
