using MySqlConnector;

namespace Database_Final.Server.Features.Auth;

public interface IAuthRepository
{
    Task<AuthUserRecord?> FindUserByEmailAsync(string email, CancellationToken cancellationToken);

    Task<AuthUserRecord?> FindUserByIdAsync(int userId, CancellationToken cancellationToken);

    Task<int> CreateUserWithEmploymentAsync(
        int businessId,
        string email,
        string passwordHash,
        string firstName,
        string lastName,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EmploymentAccessRecord>> GetEmploymentAccessAsync(int userId, CancellationToken cancellationToken);
}

public sealed class AuthRepository(MySqlDataSource dataSource) : IAuthRepository
{
    private const decimal DefaultHoursPerWeek = 40.00m;

    public Task<AuthUserRecord?> FindUserByEmailAsync(string email, CancellationToken cancellationToken) =>
        FindUserAsync(
            """
            SELECT id, business_id, email, password_hash, first_name, last_name
            FROM `User`
            WHERE LOWER(email) = LOWER(@email)
            LIMIT 1;
            """,
            cancellationToken,
            new MySqlParameter("@email", email));

    public Task<AuthUserRecord?> FindUserByIdAsync(int userId, CancellationToken cancellationToken) =>
        FindUserAsync(
            """
            SELECT id, business_id, email, password_hash, first_name, last_name
            FROM `User`
            WHERE id = @userId
            LIMIT 1;
            """,
            cancellationToken,
            new MySqlParameter("@userId", userId));

    public async Task<int> CreateUserWithEmploymentAsync(
        int businessId,
        string email,
        string passwordHash,
        string firstName,
        string lastName,
        CancellationToken cancellationToken)
    {
        const string createUserSql =
            """
            INSERT INTO `User` (
                business_id,
                email,
                password_hash,
                first_name,
                last_name)
            VALUES (
                @businessId,
                @email,
                @passwordHash,
                @firstName,
                @lastName);
            SELECT LAST_INSERT_ID();
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var resolvedBusinessId = await ResolveOrCreateBusinessIdAsync(connection, transaction, businessId, cancellationToken);

        int userId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = createUserSql;
            command.Parameters.Add(new MySqlParameter("@businessId", resolvedBusinessId));
            command.Parameters.Add(new MySqlParameter("@email", email));
            command.Parameters.Add(new MySqlParameter("@passwordHash", passwordHash));
            command.Parameters.Add(new MySqlParameter("@firstName", firstName));
            command.Parameters.Add(new MySqlParameter("@lastName", lastName));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            userId = Convert.ToInt32(result);
        }

        var departmentId = await ResolveOrCreateDepartmentIdAsync(connection, transaction, resolvedBusinessId, cancellationToken);
        var jobRoleId = await ResolveOrCreateJobRoleIdAsync(connection, transaction, departmentId, cancellationToken);

        const string createEmploymentSql =
            """
            INSERT INTO Employment (
                user_id,
                department_id,
                job_role_id,
                default_hours_per_week,
                pay_rate,
                pay_type,
                status)
            VALUES (
                @userId,
                @departmentId,
                @jobRoleId,
                @defaultHoursPerWeek,
                0.00,
                'HOURLY',
                'ACTIVE');
            SELECT LAST_INSERT_ID();
            """;

        int employmentId;
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = createEmploymentSql;
            command.Parameters.Add(new MySqlParameter("@userId", userId));
            command.Parameters.Add(new MySqlParameter("@departmentId", departmentId));
            command.Parameters.Add(new MySqlParameter("@jobRoleId", jobRoleId));
            command.Parameters.Add(new MySqlParameter("@defaultHoursPerWeek", DefaultHoursPerWeek));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            employmentId = Convert.ToInt32(result);
        }

        const string createPermissionSql =
            """
            INSERT INTO EmploymentPermission (
                employment_id,
                role)
            VALUES (
                @employmentId,
                'EMPLOYEE');
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = createPermissionSql;
            command.Parameters.Add(new MySqlParameter("@employmentId", employmentId));

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return userId;
    }

    public async Task<IReadOnlyList<EmploymentAccessRecord>> GetEmploymentAccessAsync(int userId, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT e.id,
                   e.department_id,
                   e.job_role_id,
                   d.name,
                   jr.name,
                   COALESCE(ep.role, 'EMPLOYEE'),
                   e.status
            FROM Employment AS e
            INNER JOIN Department AS d ON d.id = e.department_id
            INNER JOIN JobRole AS jr ON jr.id = e.job_role_id
            LEFT JOIN EmploymentPermission AS ep ON ep.employment_id = e.id
            WHERE e.user_id = @userId
            ORDER BY e.id;
            """;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new MySqlParameter("@userId", userId));

        var records = new List<EmploymentAccessRecord>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            records.Add(
                new EmploymentAccessRecord(
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6)));
        }

        return records;
    }

    private async Task<AuthUserRecord?> FindUserAsync(string sql, CancellationToken cancellationToken, MySqlParameter parameter)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(parameter);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new AuthUserRecord(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5));
    }

    private static async Task<int> ResolveOrCreateBusinessIdAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int preferredBusinessId,
        CancellationToken cancellationToken)
    {
        if (preferredBusinessId > 0)
        {
            const string existingBusinessSql =
                """
                SELECT id
                FROM Business
                WHERE id = @businessId
                LIMIT 1;
                """;

            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = existingBusinessSql;
            command.Parameters.Add(new MySqlParameter("@businessId", preferredBusinessId));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null)
            {
                return Convert.ToInt32(result);
            }
        }

        const string anyBusinessSql =
            """
            SELECT id
            FROM Business
            ORDER BY id
            LIMIT 1;
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = anyBusinessSql;

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null)
            {
                return Convert.ToInt32(result);
            }
        }

        const string createBusinessSql =
            """
            INSERT INTO Business (
                name,
                timezone,
                work_week_start_day)
            VALUES (
                'Default Business',
                'America/Chicago',
                0);
            SELECT LAST_INSERT_ID();
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = createBusinessSql;

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(result);
        }
    }

    private static async Task<int> ResolveOrCreateDepartmentIdAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int businessId,
        CancellationToken cancellationToken)
    {
        const string existingDepartmentSql =
            """
            SELECT id
            FROM Department
            WHERE business_id = @businessId
            ORDER BY id
            LIMIT 1;
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = existingDepartmentSql;
            command.Parameters.Add(new MySqlParameter("@businessId", businessId));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null)
            {
                return Convert.ToInt32(result);
            }
        }

        const string createDepartmentSql =
            """
            INSERT INTO Department (
                business_id,
                name)
            VALUES (
                @businessId,
                'General');
            SELECT LAST_INSERT_ID();
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = createDepartmentSql;
            command.Parameters.Add(new MySqlParameter("@businessId", businessId));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(result);
        }
    }

    private static async Task<int> ResolveOrCreateJobRoleIdAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        int departmentId,
        CancellationToken cancellationToken)
    {
        const string existingJobRoleSql =
            """
            SELECT id
            FROM JobRole
            WHERE department_id = @departmentId
            ORDER BY id
            LIMIT 1;
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = existingJobRoleSql;
            command.Parameters.Add(new MySqlParameter("@departmentId", departmentId));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            if (result is not null)
            {
                return Convert.ToInt32(result);
            }
        }

        const string createJobRoleSql =
            """
            INSERT INTO JobRole (
                department_id,
                name)
            VALUES (
                @departmentId,
                'Team Member');
            SELECT LAST_INSERT_ID();
            """;

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = createJobRoleSql;
            command.Parameters.Add(new MySqlParameter("@departmentId", departmentId));

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(result);
        }
    }
}
