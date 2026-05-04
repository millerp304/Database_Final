using MySqlConnector;

namespace Database_Final.Server.Features.Reports;

public interface IReportsRepository
{
    // Q1 — GROUP BY + SUM + TIMESTAMPDIFF across 5 joined tables
    Task<IReadOnlyList<WeeklyHoursSummaryDto>> GetWeeklyHoursSummaryAsync(
        int businessId, DateTime startUtc, DateTime endUtc, CancellationToken ct);

    // Q2 — NOT EXISTS correlated subquery
    Task<IReadOnlyList<UnscheduledEmployeeDto>> GetUnscheduledEmployeesAsync(
        int businessId, DateTime fromUtc, DateTime toUtc, CancellationToken ct);

    // Q3 — EXISTS correlated subquery (pending requests that conflict with shifts)
    Task<IReadOnlyList<ConflictingTimeOffDto>> GetConflictingTimeOffRequestsAsync(
        int businessId, CancellationToken ct);

    // Q4 — LEFT JOIN + COUNT(DISTINCT) + COALESCE + GROUP BY
    Task<IReadOnlyList<DepartmentCoverageDto>> GetDepartmentCoverageAsync(
        int businessId, DateTime startUtc, DateTime endUtc, CancellationToken ct);

    // Q5 — CTE + conditional aggregation pivot (CASE WHEN inside SUM)
    Task<IReadOnlyList<TimeOffSummaryDto>> GetTimeOffSummaryAsync(
        int businessId, CancellationToken ct);
}

public sealed class ReportsRepository(MySqlDataSource dataSource) : IReportsRepository
{
    // ----------------------------------------------------------------
    // Q1: Weekly hours per employee
    //   Technique: 5-table INNER JOIN, GROUP BY, SUM(TIMESTAMPDIFF)
    // ----------------------------------------------------------------
    public async Task<IReadOnlyList<WeeklyHoursSummaryDto>> GetWeeklyHoursSummaryAsync(
        int businessId, DateTime startUtc, DateTime endUtc, CancellationToken ct)
    {
        const string sql =
            """
            SELECT u.id                                                         AS user_id,
                   CONCAT(u.first_name, ' ', u.last_name)                      AS employee_name,
                   d.name                                                       AS department,
                   jr.name                                                      AS job_role,
                   COUNT(se.id)                                                 AS shift_count,
                   SUM(TIMESTAMPDIFF(MINUTE, se.start_datetime, se.end_datetime)) / 60.0
                                                                               AS total_hours
            FROM ScheduleEvent AS se
            INNER JOIN Employment   AS e  ON e.id  = se.employment_id
            INNER JOIN `User`       AS u  ON u.id  = e.user_id
            INNER JOIN Department   AS d  ON d.id  = e.department_id
            INNER JOIN JobRole      AS jr ON jr.id = e.job_role_id
            WHERE u.business_id       = @businessId
              AND se.status           <> 'CANCELLED'
              AND se.type             = 'SHIFT'
              AND se.start_datetime   >= @startUtc
              AND se.start_datetime   <  @endUtc
            GROUP BY u.id, u.first_name, u.last_name, d.name, jr.name
            ORDER BY total_hours DESC, employee_name;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));
        command.Parameters.Add(new MySqlParameter("@startUtc", startUtc));
        command.Parameters.Add(new MySqlParameter("@endUtc", endUtc));

        var results = new List<WeeklyHoursSummaryDto>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new WeeklyHoursSummaryDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4),
                reader.GetDecimal(5)));
        }

        return results;
    }

    // ----------------------------------------------------------------
    // Q2: Active employees with NO scheduled shift in a date window
    //   Technique: NOT EXISTS correlated subquery
    // ----------------------------------------------------------------
    public async Task<IReadOnlyList<UnscheduledEmployeeDto>> GetUnscheduledEmployeesAsync(
        int businessId, DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        const string sql =
            """
            SELECT u.id                                   AS user_id,
                   CONCAT(u.first_name, ' ', u.last_name) AS employee_name,
                   e.id                                   AS employment_id,
                   d.name                                 AS department,
                   jr.name                                AS job_role
            FROM Employment AS e
            INNER JOIN `User`     AS u  ON u.id  = e.user_id
            INNER JOIN Department AS d  ON d.id  = e.department_id
            INNER JOIN JobRole    AS jr ON jr.id = e.job_role_id
            WHERE u.business_id = @businessId
              AND e.status      = 'ACTIVE'
              AND NOT EXISTS (
                  SELECT 1
                  FROM ScheduleEvent AS se
                  WHERE se.employment_id   = e.id
                    AND se.status          = 'SCHEDULED'
                    AND se.start_datetime >= @fromUtc
                    AND se.start_datetime <  @toUtc
              )
            ORDER BY employee_name, d.name;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));
        command.Parameters.Add(new MySqlParameter("@fromUtc", fromUtc));
        command.Parameters.Add(new MySqlParameter("@toUtc", toUtc));

        var results = new List<UnscheduledEmployeeDto>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new UnscheduledEmployeeDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetString(3),
                reader.GetString(4)));
        }

        return results;
    }

    // ----------------------------------------------------------------
    // Q3: PENDING time-off requests that overlap an already-scheduled shift
    //   Technique: EXISTS correlated subquery
    // ----------------------------------------------------------------
    public async Task<IReadOnlyList<ConflictingTimeOffDto>> GetConflictingTimeOffRequestsAsync(
        int businessId, CancellationToken ct)
    {
        const string sql =
            """
            SELECT tor.id                                  AS request_id,
                   CONCAT(u.first_name, ' ', u.last_name)  AS employee_name,
                   tor.start_date,
                   tor.end_date,
                   tor.type,
                   d.name                                  AS department
            FROM TimeOffRequest AS tor
            INNER JOIN Employment AS e  ON e.id  = tor.employment_id
            INNER JOIN `User`     AS u  ON u.id  = e.user_id
            INNER JOIN Department AS d  ON d.id  = e.department_id
            WHERE u.business_id = @businessId
              AND tor.status    = 'PENDING'
              AND EXISTS (
                  SELECT 1
                  FROM ScheduleEvent AS se
                  WHERE se.employment_id  = tor.employment_id
                    AND se.status         = 'SCHEDULED'
                    AND DATE(se.start_datetime) <= tor.end_date
                    AND DATE(se.end_datetime)   >= tor.start_date
              )
            ORDER BY tor.created_at;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));

        var results = new List<ConflictingTimeOffDto>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new ConflictingTimeOffDto(
                reader.GetInt32(0),
                reader.GetString(1),
                DateOnly.FromDateTime(reader.GetDateTime(2)),
                DateOnly.FromDateTime(reader.GetDateTime(3)),
                reader.GetString(4),
                reader.GetString(5)));
        }

        return results;
    }

    // ----------------------------------------------------------------
    // Q4: Department coverage — headcount, shift count, total hours
    //   Technique: LEFT JOIN, COUNT(DISTINCT), COALESCE, GROUP BY
    // ----------------------------------------------------------------
    public async Task<IReadOnlyList<DepartmentCoverageDto>> GetDepartmentCoverageAsync(
        int businessId, DateTime startUtc, DateTime endUtc, CancellationToken ct)
    {
        const string sql =
            """
            SELECT d.id                                                          AS department_id,
                   d.name                                                        AS department_name,
                   COUNT(DISTINCT e.user_id)                                     AS active_employee_count,
                   COUNT(se.id)                                                  AS total_shifts,
                   COALESCE(
                       SUM(TIMESTAMPDIFF(MINUTE, se.start_datetime, se.end_datetime)) / 60.0,
                       0)                                                        AS total_hours
            FROM Department AS d
            INNER JOIN Employment AS e ON e.department_id = d.id
                                      AND e.status        = 'ACTIVE'
            INNER JOIN `User`     AS u ON u.id = e.user_id
                                      AND u.business_id = @businessId
            LEFT JOIN ScheduleEvent AS se ON se.employment_id   = e.id
                                         AND se.status          <> 'CANCELLED'
                                         AND se.start_datetime  >= @startUtc
                                         AND se.start_datetime  <  @endUtc
            WHERE d.business_id = @businessId
            GROUP BY d.id, d.name
            ORDER BY total_hours DESC;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));
        command.Parameters.Add(new MySqlParameter("@startUtc", startUtc));
        command.Parameters.Add(new MySqlParameter("@endUtc", endUtc));

        var results = new List<DepartmentCoverageDto>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new DepartmentCoverageDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetDecimal(4)));
        }

        return results;
    }

    // ----------------------------------------------------------------
    // Q5: Time-off request counts by type, pivoted by status
    //   Technique: CTE (WITH clause) + SUM(CASE WHEN ...) pivot
    // ----------------------------------------------------------------
    public async Task<IReadOnlyList<TimeOffSummaryDto>> GetTimeOffSummaryAsync(
        int businessId, CancellationToken ct)
    {
        const string sql =
            """
            WITH RequestCounts AS (
                SELECT tor.type,
                       tor.status,
                       COUNT(*) AS cnt
                FROM TimeOffRequest AS tor
                INNER JOIN Employment AS e ON e.id = tor.employment_id
                INNER JOIN `User`     AS u ON u.id = e.user_id
                WHERE u.business_id = @businessId
                GROUP BY tor.type, tor.status
            )
            SELECT type,
                   SUM(CASE WHEN status = 'PENDING'   THEN cnt ELSE 0 END) AS pending_count,
                   SUM(CASE WHEN status = 'APPROVED'  THEN cnt ELSE 0 END) AS approved_count,
                   SUM(CASE WHEN status = 'REJECTED'  THEN cnt ELSE 0 END) AS rejected_count,
                   SUM(CASE WHEN status = 'CANCELLED' THEN cnt ELSE 0 END) AS cancelled_count,
                   SUM(cnt)                                                 AS total
            FROM RequestCounts
            GROUP BY type
            ORDER BY type;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@businessId", businessId));

        var results = new List<TimeOffSummaryDto>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new TimeOffSummaryDto(
                reader.GetString(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetInt32(4),
                reader.GetInt32(5)));
        }

        return results;
    }
}
