using System.Text;
using MySqlConnector;

namespace Database_Final.Server.Features.TimeOff;

public interface ITimeOffRepository
{
    Task<IReadOnlyList<TimeOffRequestRecord>> GetRequestsAsync(
        int businessId,
        int? userId,
        string? status,
        CancellationToken cancellationToken);

    Task<int> CreateRequestAsync(CreateTimeOffRequest request, CancellationToken cancellationToken);

    Task<TimeOffRequestRecord?> GetByIdAsync(int requestId, int businessId, CancellationToken cancellationToken);

    Task UpdateStatusAsync(int requestId, string status, CancellationToken cancellationToken);

    Task DeleteAsync(int requestId, CancellationToken cancellationToken);
}

public sealed class TimeOffRepository(MySqlDataSource dataSource) : ITimeOffRepository
{
    public async Task<IReadOnlyList<TimeOffRequestRecord>> GetRequestsAsync(
        int businessId,
        int? userId,
        string? status,
        CancellationToken cancellationToken)
    {
        var sqlBuilder = new StringBuilder(
            """
            SELECT tor.id,
                   tor.employment_id,
                   u.id,
                   CONCAT(u.first_name, ' ', u.last_name) AS employee_name,
                   d.name,
                   jr.name,
                   tor.start_date,
                   tor.end_date,
                   tor.type,
                   tor.status,
                   tor.reason,
                   tor.created_at
            FROM TimeOffRequest AS tor
            INNER JOIN Employment AS e ON e.id = tor.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            INNER JOIN Department AS d ON d.id = e.department_id
            INNER JOIN JobRole AS jr ON jr.id = e.job_role_id
            WHERE u.business_id = @businessId
            """);

        if (userId.HasValue)
        {
            sqlBuilder.AppendLine("  AND u.id = @userId");
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            sqlBuilder.AppendLine("  AND tor.status = @status");
        }

        sqlBuilder.AppendLine("ORDER BY tor.created_at DESC;");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sqlBuilder.ToString();
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));

        if (userId.HasValue)
        {
            command.Parameters.Add(new MySqlParameter("@userId", userId.Value));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            command.Parameters.Add(new MySqlParameter("@status", status));
        }

        var records = new List<TimeOffRequestRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var createdAtUtc = DateTime.SpecifyKind(reader.GetDateTime(11), DateTimeKind.Utc);

            records.Add(
                new TimeOffRequestRecord(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    DateOnly.FromDateTime(reader.GetDateTime(6)),
                    DateOnly.FromDateTime(reader.GetDateTime(7)),
                    reader.GetString(8),
                    reader.GetString(9),
                    reader.IsDBNull(10) ? null : reader.GetString(10),
                    createdAtUtc));
        }

        return records;
    }

    public async Task<int> CreateRequestAsync(CreateTimeOffRequest request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO TimeOffRequest (
                employment_id,
                start_date,
                end_date,
                type,
                status,
                reason)
            VALUES (
                @employmentId,
                @startDate,
                @endDate,
                @type,
                'PENDING',
                @reason);
            SELECT LAST_INSERT_ID();
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@employmentId", request.EmploymentId));
        command.Parameters.Add(new MySqlParameter("@startDate", request.StartDate.ToDateTime(TimeOnly.MinValue)));
        command.Parameters.Add(new MySqlParameter("@endDate", request.EndDate.ToDateTime(TimeOnly.MinValue)));
        command.Parameters.Add(new MySqlParameter("@type", request.Type));
        command.Parameters.Add(new MySqlParameter("@reason", request.Reason));

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<TimeOffRequestRecord?> GetByIdAsync(int requestId, int businessId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT tor.id,
                   tor.employment_id,
                   u.id,
                   CONCAT(u.first_name, ' ', u.last_name) AS employee_name,
                   d.name,
                   jr.name,
                   tor.start_date,
                   tor.end_date,
                   tor.type,
                   tor.status,
                   tor.reason,
                   tor.created_at
            FROM TimeOffRequest AS tor
            INNER JOIN Employment AS e ON e.id = tor.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            INNER JOIN Department AS d ON d.id = e.department_id
            INNER JOIN JobRole AS jr ON jr.id = e.job_role_id
            WHERE tor.id = @requestId
              AND u.business_id = @businessId
            LIMIT 1;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@requestId", requestId));
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var createdAtUtc = DateTime.SpecifyKind(reader.GetDateTime(11), DateTimeKind.Utc);

        return new TimeOffRequestRecord(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            DateOnly.FromDateTime(reader.GetDateTime(6)),
            DateOnly.FromDateTime(reader.GetDateTime(7)),
            reader.GetString(8),
            reader.GetString(9),
            reader.IsDBNull(10) ? null : reader.GetString(10),
            createdAtUtc);
    }

    public async Task UpdateStatusAsync(int requestId, string status, CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE TimeOffRequest
            SET status = @status
            WHERE id = @requestId;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@requestId", requestId));
        command.Parameters.Add(new MySqlParameter("@status", status));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(int requestId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            DELETE FROM TimeOffRequest
            WHERE id = @requestId;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@requestId", requestId));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
