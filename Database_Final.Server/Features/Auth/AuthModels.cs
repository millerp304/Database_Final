namespace Database_Final.Server.Features.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed class RegisterRequest
{
    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public int? BusinessId { get; init; }
}

public sealed record EmploymentAccessDto(
    int EmploymentId,
    int DepartmentId,
    int JobRoleId,
    string DepartmentName,
    string JobRoleName,
    string Role,
    string Status);

public sealed record AuthUserProfile(
    int UserId,
    int BusinessId,
    string Email,
    string FirstName,
    string LastName,
    IReadOnlyList<EmploymentAccessDto> Employments,
    bool IsManagerOrAdmin);

public sealed record LoginResponse(AuthUserProfile User);

public sealed record AuthUserRecord(
    int UserId,
    int BusinessId,
    string Email,
    string PasswordHash,
    string FirstName,
    string LastName);

public sealed record EmploymentAccessRecord(
    int EmploymentId,
    int DepartmentId,
    int JobRoleId,
    string DepartmentName,
    string JobRoleName,
    string Role,
    string Status);
