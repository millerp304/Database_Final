using MySqlConnector;

namespace Database_Final.Server.Features.Common;

public interface IPermissionRepository
{
    Task<bool> UserHasManagerOrAdminRoleAsync(int userId, int businessId, CancellationToken cancellationToken);

    Task<bool> EmploymentOwnedByUserAsync(int employmentId, int userId, int businessId, CancellationToken cancellationToken);

    Task<bool> EmploymentActiveInBusinessAsync(int employmentId, int businessId, CancellationToken cancellationToken);

    Task<bool> ScheduleEventInBusinessAsync(int scheduleEventId, int businessId, CancellationToken cancellationToken);

    Task<bool> TimeOffRequestOwnedByUserAsync(int requestId, int userId, int businessId, CancellationToken cancellationToken);

    Task<bool> TimeOffRequestInBusinessAsync(int requestId, int businessId, CancellationToken cancellationToken);
}

public sealed class PermissionRepository(MySqlDataSource dataSource) : IPermissionRepository
{
    public Task<bool> UserHasManagerOrAdminRoleAsync(int userId, int businessId, CancellationToken cancellationToken) =>
        ExistsAsync(
            """
            SELECT 1
            FROM Employment AS e
            INNER JOIN EmploymentPermission AS ep ON ep.employment_id = e.id
            INNER JOIN `User` AS u ON u.id = e.user_id
            WHERE u.id = @userId
              AND u.business_id = @businessId
              AND e.status = 'ACTIVE'
              AND ep.role IN ('ADMIN', 'MANAGER')
            LIMIT 1;
            """,
            cancellationToken,
            [
                new("@userId", userId),
                new("@businessId", businessId)
            ]);

    public Task<bool> EmploymentOwnedByUserAsync(int employmentId, int userId, int businessId, CancellationToken cancellationToken) =>
        ExistsAsync(
            """
            SELECT 1
            FROM Employment AS e
            INNER JOIN `User` AS u ON u.id = e.user_id
            WHERE e.id = @employmentId
              AND u.id = @userId
              AND u.business_id = @businessId
            LIMIT 1;
            """,
            cancellationToken,
            [
                new("@employmentId", employmentId),
                new("@userId", userId),
                new("@businessId", businessId)
            ]);

    public Task<bool> EmploymentActiveInBusinessAsync(int employmentId, int businessId, CancellationToken cancellationToken) =>
        ExistsAsync(
            """
            SELECT 1
            FROM Employment AS e
            INNER JOIN `User` AS u ON u.id = e.user_id
            WHERE e.id = @employmentId
              AND u.business_id = @businessId
              AND e.status = 'ACTIVE'
            LIMIT 1;
            """,
            cancellationToken,
            [
                new("@employmentId", employmentId),
                new("@businessId", businessId)
            ]);

    public Task<bool> ScheduleEventInBusinessAsync(int scheduleEventId, int businessId, CancellationToken cancellationToken) =>
        ExistsAsync(
            """
            SELECT 1
            FROM ScheduleEvent AS se
            INNER JOIN Employment AS e ON e.id = se.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            WHERE se.id = @scheduleEventId
              AND u.business_id = @businessId
            LIMIT 1;
            """,
            cancellationToken,
            [
                new("@scheduleEventId", scheduleEventId),
                new("@businessId", businessId)
            ]);

    public Task<bool> TimeOffRequestOwnedByUserAsync(int requestId, int userId, int businessId, CancellationToken cancellationToken) =>
        ExistsAsync(
            """
            SELECT 1
            FROM TimeOffRequest AS tor
            INNER JOIN Employment AS e ON e.id = tor.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            WHERE tor.id = @requestId
              AND u.id = @userId
              AND u.business_id = @businessId
            LIMIT 1;
            """,
            cancellationToken,
            [
                new("@requestId", requestId),
                new("@userId", userId),
                new("@businessId", businessId)
            ]);

    public Task<bool> TimeOffRequestInBusinessAsync(int requestId, int businessId, CancellationToken cancellationToken) =>
        ExistsAsync(
            """
            SELECT 1
            FROM TimeOffRequest AS tor
            INNER JOIN Employment AS e ON e.id = tor.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            WHERE tor.id = @requestId
              AND u.business_id = @businessId
            LIMIT 1;
            """,
            cancellationToken,
            [
                new("@requestId", requestId),
                new("@businessId", businessId)
            ]);

    private async Task<bool> ExistsAsync(
        string sql,
        CancellationToken cancellationToken,
        IReadOnlyCollection<MySqlParameter> parameters)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }
}
