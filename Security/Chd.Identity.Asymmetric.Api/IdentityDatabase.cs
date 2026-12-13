using System.Text.RegularExpressions;
using Npgsql;

public static class IdentityDatabase
{
    public static async Task EnsureAsync(string connectionString)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(target.Database))
            throw new InvalidOperationException("Connection string is missing a database name.");
        if (!Regex.IsMatch(target.Database, "^[A-Za-z_][A-Za-z0-9_]*$"))
            throw new InvalidOperationException($"Database name '{target.Database}' is not a simple identifier.");

        var admin = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(admin.ConnectionString);
        await connection.OpenAsync();
        await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        exists.Parameters.AddWithValue("name", target.Database);
        if (await exists.ExecuteScalarAsync() != null)
            return;

        Console.WriteLine($"Creating PostgreSQL database '{target.Database}'...");
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{target.Database}\"", connection);
        await create.ExecuteNonQueryAsync();
    }

    public static void WaitForUserTable(string connectionString)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                using var connection = new NpgsqlConnection(connectionString);
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM \"user\"";
                command.ExecuteScalar();
                return;
            }
            catch (NpgsqlException)
            {
                Thread.Sleep(300);
            }
        }

        throw new InvalidOperationException("Chd.Migrations did not create the user table.");
    }
}
