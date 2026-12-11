using System.Diagnostics;
using System.Text.RegularExpressions;
using Npgsql;

namespace Chd.Pos.Api.Data;

/// <summary>
/// Uses the same PostgreSQL server as the Workflow demo and creates the chd_pos database when it is missing.
/// </summary>
public static class PosDatabaseBootstrap
{
    public static async Task EnsureAsync(string connectionString, string contentRoot, CancellationToken cancellationToken = default)
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(target.Database))
            throw new InvalidOperationException("Connection string is missing a Database name.");

        var admin = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" };

        if (await ProbeAsync(admin.ConnectionString, cancellationToken) == ProbeResult.AuthFailed)
        {
            throw new InvalidOperationException(
                "PostgreSQL is running, but the demo login was rejected. " +
                "Both demos use the server started from Workflow/Chd.Workflow.Sample/docker-compose.yml.");
        }

        if (await ProbeAsync(admin.ConnectionString, cancellationToken) != ProbeResult.Ready)
        {
            switch (await DockerStatusAsync(cancellationToken))
            {
                case DockerStatus.NotInstalled:
                    throw new InvalidOperationException(
                        "Docker is not installed. Install Docker Desktop and run the demo again." +
                        Environment.NewLine + "https://docs.docker.com/get-docker/");
                case DockerStatus.NotRunning:
                    throw new InvalidOperationException(
                        "Docker is installed, but it is not running. Start Docker Desktop and run the demo again.");
            }

            Console.WriteLine("PostgreSQL is not running. Starting the shared server...");
            await StartSharedServerAsync(contentRoot, cancellationToken);
            await WaitUntilReadyAsync(admin.ConnectionString, cancellationToken);
        }

        await CreateDatabaseAsync(admin.ConnectionString, target.Database!, cancellationToken);
        Console.WriteLine($"PostgreSQL database '{target.Database}' is ready.");
        await EnsureRedisAsync(contentRoot, cancellationToken);
    }

    private static async Task EnsureRedisAsync(string contentRoot, CancellationToken cancellationToken)
    {
        const int redisPort = 3334;
        if (await PortOpenAsync(redisPort, cancellationToken))
            return;

        Console.WriteLine("Redis is not running. Starting chd-redis...");
        var composeFile = FindRepoFile(contentRoot, "docker-compose.monitoring.yml");
        var composeDirectory = Path.GetDirectoryName(composeFile)!;
        var (runCode, output) = await RunProcessAsync(
            "docker",
            $"compose -f \"{composeFile}\" up -d redis",
            composeDirectory,
            cancellationToken,
            TimeSpan.FromMinutes(3));
        if (runCode != 0)
            throw new InvalidOperationException("Docker could not start Redis." + Environment.NewLine + output);

        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await PortOpenAsync(redisPort, cancellationToken))
                return;
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        throw new InvalidOperationException("Redis did not accept connections on port 3334.");
    }

    private static async Task<bool> PortOpenAsync(int port, CancellationToken cancellationToken)
    {
        try
        {
            using var client = new System.Net.Sockets.TcpClient();
            await client.ConnectAsync("127.0.0.1", port, cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task CreateDatabaseAsync(string adminConnectionString, string database, CancellationToken cancellationToken)
    {
        if (!Regex.IsMatch(database, "^[A-Za-z_][A-Za-z0-9_]*$"))
            throw new InvalidOperationException($"Database name '{database}' is not a simple identifier.");

        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        exists.Parameters.AddWithValue("name", database);
        if (await exists.ExecuteScalarAsync(cancellationToken) != null)
            return;

        Console.WriteLine($"Creating PostgreSQL database '{database}'...");
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", connection);
        await create.ExecuteNonQueryAsync(cancellationToken);
        NpgsqlConnection.ClearAllPools();
    }

    private static async Task StartSharedServerAsync(string contentRoot, CancellationToken cancellationToken)
    {
        var composeFile = FindComposeFile(contentRoot);
        var composeDirectory = Path.GetDirectoryName(composeFile)!;
        var (code, output) = await RunProcessAsync(
            "docker",
            $"compose -f \"{composeFile}\" up -d",
            composeDirectory,
            cancellationToken,
            TimeSpan.FromMinutes(5));

        if (code != 0)
        {
            throw new InvalidOperationException(
                "Docker could not start PostgreSQL. Start Docker Desktop and run the demo again." +
                Environment.NewLine + output);
        }
    }

    private static async Task<DockerStatus> DockerStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            var (code, output) = await RunProcessAsync(
                "docker",
                "info",
                Environment.CurrentDirectory,
                cancellationToken,
                TimeSpan.FromSeconds(20));
            if (code == 0)
                return DockerStatus.Ready;

            if (output.Contains("not recognized", StringComparison.OrdinalIgnoreCase) ||
                output.Contains("No such file", StringComparison.OrdinalIgnoreCase))
                return DockerStatus.NotInstalled;

            return DockerStatus.NotRunning;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return DockerStatus.NotInstalled;
        }
    }

    private static string FindRepoFile(string contentRoot, string fileName)
    {
        var directory = new DirectoryInfo(contentRoot);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, fileName);
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new InvalidOperationException($"'{fileName}' was not found.");
    }

    private static string FindComposeFile(string contentRoot)
    {
        var directory = new DirectoryInfo(contentRoot);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "Workflow", "Chd.Workflow.Sample", "docker-compose.yml");
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The shared PostgreSQL compose file was not found.");
    }

    private static async Task WaitUntilReadyAsync(string connectionString, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await ProbeAsync(connectionString, cancellationToken) == ProbeResult.Ready)
                return;

            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }

        throw new InvalidOperationException("PostgreSQL did not accept connections in time.");
    }

    private static async Task<ProbeResult> ProbeAsync(string connectionString, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            return ProbeResult.Ready;
        }
        catch (Exception ex)
        {
            return Classify(ex);
        }
    }

    private static async Task<(int ExitCode, string Output)> RunProcessAsync(
        string fileName,
        string arguments,
        string workingDirectory,
        CancellationToken cancellationToken,
        TimeSpan timeout)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        };

        process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            try { process.Kill(entireProcessTree: true); } catch { /* already exited */ }
            throw new InvalidOperationException($"'{fileName} {arguments}' timed out.");
        }

        return (process.ExitCode, ((await stdout) + (await stderr)).Trim());
    }

    private static ProbeResult Classify(Exception exception)
    {
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is PostgresException postgres && postgres.SqlState == "3D000")
                return ProbeResult.DatabaseMissing;
            if (current is PostgresException auth && auth.SqlState == "28P01")
                return ProbeResult.AuthFailed;
        }

        return ProbeResult.Unreachable;
    }

    private enum ProbeResult
    {
        Ready,
        DatabaseMissing,
        AuthFailed,
        Unreachable,
    }

    private enum DockerStatus
    {
        Ready,
        NotInstalled,
        NotRunning,
    }
}
