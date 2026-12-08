using System.Diagnostics;
using Npgsql;

namespace Chd.Purchasing.Workflow.Data;

public static class PurchasingDatabase
{
    public static async Task EnsureAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(target.Database))
            throw new InvalidOperationException("Connection string is missing a Database name.");

        var admin = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" };
        try
        {
            await using var connection = new NpgsqlConnection(admin.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
            exists.Parameters.AddWithValue("name", target.Database);
            if (await exists.ExecuteScalarAsync(cancellationToken) == null)
            {
                await using var create = new NpgsqlCommand($"CREATE DATABASE \"{target.Database}\"", connection);
                await create.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch (NpgsqlException ex)
        {
            throw new InvalidOperationException(DockerHint(target.Host, target.Port), ex);
        }

        await using var schema = new NpgsqlConnection(target.ConnectionString);
        await schema.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("CREATE SCHEMA IF NOT EXISTS work_flow", schema);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static async Task EnsureCurrentColumnsAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DO $body$
            BEGIN
              IF EXISTS (
                  SELECT 1 FROM information_schema.tables
                  WHERE table_schema = 'work_flow' AND table_name = 'workflow_instances')
              THEN
                ALTER TABLE work_flow.workflow_instances
                  ADD COLUMN IF NOT EXISTS definition_snapshot_json TEXT NULL;
              END IF;

              IF EXISTS (
                  SELECT 1 FROM information_schema.tables
                  WHERE table_schema = 'public' AND table_name = 'workflow_instances')
              THEN
                ALTER TABLE public.workflow_instances
                  ADD COLUMN IF NOT EXISTS definition_snapshot_json TEXT NULL;
              END IF;
            END
            $body$;
            """;

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string DockerHint(string? host, int port)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("docker", "info")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            });
            if (process == null)
                return "Docker is not installed. Install Docker Desktop, start it, and run the demo again: https://docs.docker.com/get-docker/";

            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(20000))
            {
                try { process.Kill(entireProcessTree: true); } catch { /* already exited */ }
                return "Docker Desktop is closed. Open Docker Desktop and run the demo again.";
            }

            var error = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
            if (process.ExitCode == 0)
                return $"PostgreSQL is not reachable at {host}:{port}. Start Docker Desktop and run the demo again.";

            if (error.Contains("not recognized", StringComparison.OrdinalIgnoreCase))
                return "Docker is not installed. Install Docker Desktop, start it, and run the demo again: https://docs.docker.com/get-docker/";

            return "Docker is installed, but the Docker engine is not running. Start Docker Desktop and run the demo again.";
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return "Docker is not installed. Install Docker Desktop, start it, and run the demo again: https://docs.docker.com/get-docker/";
        }
    }
}
