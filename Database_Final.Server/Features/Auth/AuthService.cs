using System.ComponentModel.DataAnnotations;
using Database_Final.Server.Configuration;
using Database_Final.Server.Infrastructure;
using Database_Final.Server.Security;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace Database_Final.Server.Features.Auth;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<AuthUserProfile> GetCurrentUserAsync(int userId, CancellationToken cancellationToken);
}

public sealed class AuthService(
    IAuthRepository authRepository,
    IPasswordVerifier passwordVerifier,
    IPasswordHasher passwordHasher,
    IOptions<DevAuthSettings> devAuthSettingsOptions) : IAuthService
{
    private readonly DevAuthSettings _devAuthSettings = devAuthSettingsOptions.Value;

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var user = await authRepository.FindUserByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null || !passwordVerifier.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        var profile = await BuildProfileAsync(user, cancellationToken);
        return new LoginResponse(profile);
    }

    public async Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var email = request.Email.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_NAME", "First and last name are required.");
        }

        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_EMAIL", "A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "INVALID_PASSWORD", "Password must be at least 8 characters.");
        }

        var existingUser = await authRepository.FindUserByEmailAsync(email, cancellationToken);
        if (existingUser is not null)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "EMAIL_IN_USE", "An account with that email already exists.");
        }

        try
        {
            var businessId = request.BusinessId ?? _devAuthSettings.DefaultBusinessId;
            var userId = await authRepository.CreateUserWithEmploymentAsync(
                businessId,
                email,
                passwordHasher.Hash(request.Password),
                firstName,
                lastName,
                cancellationToken);

            var savedUser = await authRepository.FindUserByIdAsync(userId, cancellationToken);
            if (savedUser is null)
            {
                throw new ApiException(StatusCodes.Status500InternalServerError, "REGISTER_SAVE_FAILED", "Failed to load the saved account.");
            }

            var profile = await BuildProfileAsync(savedUser, cancellationToken);
            return new LoginResponse(profile);
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "EMAIL_IN_USE", "An account with that email already exists.");
        }
        catch (MySqlException exception) when (exception.Number == 1452)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "REGISTRATION_SETUP_REQUIRED",
                "Registration could not finish because the business, department, or job role setup is incomplete.");
        }
    }

    public async Task<AuthUserProfile> GetCurrentUserAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await authRepository.FindUserByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "USER_NOT_FOUND", "User no longer exists.");
        }

        return await BuildProfileAsync(user, cancellationToken);
    }

    private async Task<AuthUserProfile> BuildProfileAsync(AuthUserRecord user, CancellationToken cancellationToken)
    {
        var employments = await authRepository.GetEmploymentAccessAsync(user.UserId, cancellationToken);
        var mappedEmployments = employments
            .Select(
                access => new EmploymentAccessDto(
                    access.EmploymentId,
                    access.DepartmentId,
                    access.JobRoleId,
                    access.DepartmentName,
                    access.JobRoleName,
                    access.Role,
                    access.Status))
            .ToList();

        var isManagerOrAdmin = mappedEmployments.Any(
            employment =>
                employment.Status.Equals("ACTIVE", StringComparison.OrdinalIgnoreCase) &&
                (employment.Role.Equals("MANAGER", StringComparison.OrdinalIgnoreCase) ||
                 employment.Role.Equals("ADMIN", StringComparison.OrdinalIgnoreCase)));

        return new AuthUserProfile(
            user.UserId,
            user.BusinessId,
            user.Email,
            user.FirstName,
            user.LastName,
            mappedEmployments,
            isManagerOrAdmin);
    }
}
