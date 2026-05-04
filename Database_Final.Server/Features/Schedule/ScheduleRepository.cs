using System.Text;
using MySqlConnector;

namespace Database_Final.Server.Features.Schedule;

public interface IScheduleRepository
{
    Task<IReadOnlyList<ScheduleEventRecord>> GetEventsAsync(
        int businessId,
        int userId,
        bool includeTeam,
        DateTime startUtc,
        DateTime endUtc,
        int? departmentId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EmploymentOptionRecord>> GetTeamEmploymentsAsync(int businessId, CancellationToken cancellationToken);

    Task<ScheduleEventRecord?> GetEventByIdAsync(int eventId, int businessId, CancellationToken cancellationToken);

    Task<int> CreateEventAsync(UpsertScheduleEventRequest request, CancellationToken cancellationToken);

    Task UpdateEventAsync(int id, UpsertScheduleEventRequest request, CancellationToken cancellationToken);

    Task CancelEventAsync(int id, CancellationToken cancellationToken);

    Task<bool> HasOverlappingShiftAsync(
        int employmentId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeEventId,
        CancellationToken cancellationToken);

    Task<bool> HasApprovedTimeOffConflictAsync(int employmentId, DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken);
}

public sealed class ScheduleRepository(MySqlDataSource dataSource) : IScheduleRepository
{
    public async Task<IReadOnlyList<ScheduleEventRecord>> GetEventsAsync(
        int businessId,
        int userId,
        bool includeTeam,
        DateTime startUtc,
        DateTime endUtc,
        int? departmentId,
        CancellationToken cancellationToken)
    {
        var sqlBuilder = new StringBuilder(
            """
            SELECT se.id,
                   se.employment_id,
                   u.id,
                   CONCAT(u.first_name, ' ', u.last_name) AS employee_name,
                   d.name,
                   jr.name,
                   se.start_datetime,
                   se.end_datetime,
                   se.type,
                   se.status,
                   se.source,
                   se.notes
            FROM ScheduleEvent AS se
            INNER JOIN Employment AS e ON e.id = se.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            INNER JOIN Department AS d ON d.id = e.department_id
            INNER JOIN JobRole AS jr ON jr.id = e.job_role_id
            WHERE u.business_id = @businessId
              AND se.status <> 'CANCELLED'
              AND se.start_datetime < @endUtc
              AND se.end_datetime > @startUtc
            """);

        if (!includeTeam)
        {
            sqlBuilder.AppendLine("  AND u.id = @userId");
        }

        if (departmentId.HasValue)
        {
            sqlBuilder.AppendLine("  AND d.id = @departmentId");
        }

        sqlBuilder.AppendLine();
        sqlBuilder.AppendLine("ORDER BY se.start_datetime, employee_name;");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sqlBuilder.ToString();
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));
        command.Parameters.Add(new MySqlParameter("@startUtc", startUtc));
        command.Parameters.Add(new MySqlParameter("@endUtc", endUtc));

        if (!includeTeam)
        {
            command.Parameters.Add(new MySqlParameter("@userId", userId));
        }

        if (departmentId.HasValue)
        {
            command.Parameters.Add(new MySqlParameter("@departmentId", departmentId.Value));
        }

        var records = new List<ScheduleEventRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(MapEvent(reader));
        }

        return records;
    }

    public async Task<IReadOnlyList<EmploymentOptionRecord>> GetTeamEmploymentsAsync(int businessId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT e.id,
                   u.id,
                   CONCAT(u.first_name, ' ', u.last_name) AS employee_name,
                   d.name,
                   jr.name,
                   e.status
            FROM Employment AS e
            INNER JOIN `User` AS u ON u.id = e.user_id
            INNER JOIN Department AS d ON d.id = e.department_id
            INNER JOIN JobRole AS jr ON jr.id = e.job_role_id
            WHERE u.business_id = @businessId
            ORDER BY employee_name, d.name, jr.name;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));

        var records = new List<EmploymentOptionRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(
                new EmploymentOptionRecord(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5)));
        }

        return records;
    }

    public async Task<ScheduleEventRecord?> GetEventByIdAsync(int eventId, int businessId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT se.id,
                   se.employment_id,
                   u.id,
                   CONCAT(u.first_name, ' ', u.last_name) AS employee_name,
                   d.name,
                   jr.name,
                   se.start_datetime,
                   se.end_datetime,
                   se.type,
                   se.status,
                   se.source,
                   se.notes
            FROM ScheduleEvent AS se
            INNER JOIN Employment AS e ON e.id = se.employment_id
            INNER JOIN `User` AS u ON u.id = e.user_id
            INNER JOIN Department AS d ON d.id = e.department_id
            INNER JOIN JobRole AS jr ON jr.id = e.job_role_id
            WHERE se.id = @eventId
              AND u.business_id = @businessId
            LIMIT 1;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@eventId", eventId));
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? MapEvent(reader) : null;
    }

    public async Task<int> CreateEventAsync(UpsertScheduleEventRequest request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            INSERT INTO ScheduleEvent (
                employment_id,
                start_datetime,
                end_datetime,
                type,
                status,
                source,
                notes)
            VALUES (
                @employmentId,
                @startUtc,
                @endUtc,
                @type,
                @status,
                @source,
                @notes);
            SELECT LAST_INSERT_ID();
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@employmentId", request.EmploymentId));
        command.Parameters.Add(new MySqlParameter("@startUtc", request.StartDateTime.UtcDateTime));
        command.Parameters.Add(new MySqlParameter("@endUtc", request.EndDateTime.UtcDateTime));
        command.Parameters.Add(new MySqlParameter("@type", request.Type));
        command.Parameters.Add(new MySqlParameter("@status", request.Status));
        command.Parameters.Add(new MySqlParameter("@source", request.Source));
        command.Parameters.Add(new MySqlParameter("@notes", request.Notes));

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task UpdateEventAsync(int id, UpsertScheduleEventRequest request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE ScheduleEvent
            SET employment_id = @employmentId,
                start_datetime = @startUtc,
                end_datetime = @endUtc,
                type = @type,
                status = @status,
                source = @source,
                notes = @notes
            WHERE id = @id;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@id", id));
        command.Parameters.Add(new MySqlParameter("@employmentId", request.EmploymentId));
        command.Parameters.Add(new MySqlParameter("@startUtc", request.StartDateTime.UtcDateTime));
        command.Parameters.Add(new MySqlParameter("@endUtc", request.EndDateTime.UtcDateTime));
        command.Parameters.Add(new MySqlParameter("@type", request.Type));
        command.Parameters.Add(new MySqlParameter("@status", request.Status));
        command.Parameters.Add(new MySqlParameter("@source", request.Source));
        command.Parameters.Add(new MySqlParameter("@notes", request.Notes));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task CancelEventAsync(int id, CancellationToken cancellationToken)
    {
        const string sql =
            """
            UPDATE ScheduleEvent
            SET status = 'CANCELLED'
            WHERE id = @id;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@id", id));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> HasOverlappingShiftAsync(
        int employmentId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeEventId,
        CancellationToken cancellationToken)
    {
        var sqlBuilder = new StringBuilder(
            """
            SELECT 1
            FROM ScheduleEvent AS se
            WHERE se.employment_id = @employmentId
              AND se.status <> 'CANCELLED'
              AND se.start_datetime < @endUtc
              AND se.end_datetime > @startUtc
            """);

        if (excludeEventId.HasValue)
        {
            sqlBuilder.AppendLine("  AND se.id <> @excludeEventId");
        }

        sqlBuilder.AppendLine();
        sqlBuilder.AppendLine("LIMIT 1;");

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sqlBuilder.ToString();
        command.Parameters.Add(new MySqlParameter("@employmentId", employmentId));
        command.Parameters.Add(new MySqlParameter("@startUtc", startUtc));
        command.Parameters.Add(new MySqlParameter("@endUtc", endUtc));

        if (excludeEventId.HasValue)
        {
            command.Parameters.Add(new MySqlParameter("@excludeEventId", excludeEventId.Value));
        }

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }

    public async Task<bool> HasApprovedTimeOffConflictAsync(
        int employmentId,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT 1
            FROM TimeOffRequest AS tor
            WHERE tor.employment_id = @employmentId
              AND tor.status = 'APPROVED'
              AND tor.start_date <= DATE(@endUtc)
              AND tor.end_date >= DATE(@startUtc)
            LIMIT 1;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@employmentId", employmentId));
        command.Parameters.Add(new MySqlParameter("@startUtc", startUtc));
        command.Parameters.Add(new MySqlParameter("@endUtc", endUtc));

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null;
    }

    private static ScheduleEventRecord MapEvent(MySqlDataReader reader)
    {
        var startUtc = DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc);
        var endUtc = DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc);

        return new ScheduleEventRecord(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            startUtc,
            endUtc,
            reader.GetString(8),
            reader.GetString(9),
            reader.GetString(10),
            reader.IsDBNull(11) ? null : reader.GetString(11));
    }
}
