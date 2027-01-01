using System.Diagnostics;
using System.Net.Http;

var root = FindRepoRoot();
var demos = new Demo[]
{
    new(
        "1",
        "Chd Auto UI",
        "Chd.AutoUI. The API and the screen start together.",
        "http://localhost:4000",
        [
            new Step("dotnet", "run --urls http://localhost:5218", Path.Combine(root, "AutoUI", "Chd.Pos.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "AutoUI", "chd.pos.web"), Spa: false),
        ],
        Path.Combine(root, "AutoUI", "chd.pos.web"),
        "http://localhost:5218/api/metadata",
        "Chd.Pos.Api",
        Libraries: "Chd.AutoUI, chd-auto-ui-react, Chd.Mapping.Roslyn, Chd.Logging, Chd.Caching, Chd.Migrations"),
    new(
        "2",
        "Workflow Before Implementing Demo",
        "Purchase requests. The next approver is chosen by if-else in the API. Workflow is not connected.",
        "http://localhost:3337",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3336", Path.Combine(root, "Workflow", "Chd.Purchasing"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Workflow", "chd.purchasing.web"), Spa: false),
        ],
        Path.Combine(root, "Workflow", "chd.purchasing.web"),
        "http://localhost:3336/api/requests",
        "Chd.Purchasing",
        false),
    new(
        "3",
        "Workflow After Implementing Demo",
        "Purchase requests. The next approver comes from the workflow stored in the database.",
        "http://localhost:3339",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3338", Path.Combine(root, "Workflow", "Chd.Purchasing.Workflow"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Workflow", "chd.purchasing.workflow.web"), Spa: false),
        ],
        Path.Combine(root, "Workflow", "chd.purchasing.workflow.web"),
        "http://localhost:3338/api/requests",
        "Chd.Purchasing.Workflow",
        Libraries: "Chd.Workflow, qp-workflow-react"),
    new(
        "4",
        "Object storage",
        "Chd.Min.IO. Image pipeline, plain files, resize on read, versioned replace and delete, and a local folder.",
        "http://localhost:3349",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3348", Path.Combine(root, "ObjectStorage", "Chd.Gallery.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "ObjectStorage", "chd.gallery.web"), Spa: false),
        ],
        Path.Combine(root, "ObjectStorage", "chd.gallery.web"),
        "http://localhost:3348/api/media",
        "Chd.Gallery.Api",
        false,
        true,
        Libraries: "Chd.Min.IO"),
    new(
        "5",
        "NoSQL notes",
        "Chd.Mongo.Client. AddMongoDB reads the MongoDB section and registers IMongoDatabase. The controller receives it through dependency injection.",
        "http://localhost:3351",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3350", Path.Combine(root, "NoSql", "Chd.Notes.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "NoSql", "chd.notes.web"), Spa: false),
        ],
        Path.Combine(root, "NoSql", "chd.notes.web"),
        "http://localhost:3350/api/notes",
        "Chd.Notes.Api",
        false,
        false,
        true,
        "Chd.Mongo.Client"),
    new(
        "6",
        "MessageBrokers",
        "Chd.Kafka and Chd.MQ. PublishAsync on both brokers, and MQUtils.PublishAsync. The consumer puts the note back on the screen.",
        "http://localhost:3353",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3352", Path.Combine(root, "MessageBrokers", "Chd.Dispatch.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "MessageBrokers", "chd.dispatch.web"), Spa: false),
        ],
        Path.Combine(root, "MessageBrokers", "chd.dispatch.web"),
        "http://localhost:3352/api/dispatch",
        "Chd.Dispatch.Api",
        false,
        false,
        false,
        "Chd.Kafka, Chd.MQ",
        true),
    new(
        "7",
        "WebSocket room",
        "Chd.Web.Socket. The socket stays open. OnMessage broadcasts to every connected browser. BroadcastMessage pushes from the API.",
        "http://localhost:3355",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3354", Path.Combine(root, "Socket", "Chd.Room.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Socket", "chd.room.web"), Spa: false),
        ],
        Path.Combine(root, "Socket", "chd.room.web"),
        "http://localhost:3354/api/room",
        "Chd.Room.Api",
        false,
        Libraries: "Chd.Web.Socket"),
    new(
        "8",
        "Book search",
        "Chd.ElasticSearch. Fifteen hadith books in Turkish and English are downloaded, paged, and indexed with Lucene on disk. Search in either language finds the book and the page.",
        "http://localhost:3357",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3356", Path.Combine(root, "Search", "Chd.Books.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Search", "chd.books.web"), Spa: false),
        ],
        Path.Combine(root, "Search", "chd.books.web"),
        "http://localhost:3356/api/books",
        "Chd.Books.Api",
        false,
        Libraries: "Chd.ElasticSearch"),
    new(
        "9",
        "Climate sensor",
        "Chd.MQTT. A room sensor publishes temperature and humidity to a broker running inside the API. The screen draws each reading as it arrives.",
        "http://localhost:3359",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3358", Path.Combine(root, "Mqtt", "Chd.Climate.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Mqtt", "chd.climate.web"), Spa: false),
        ],
        Path.Combine(root, "Mqtt", "chd.climate.web"),
        "http://localhost:3358/api/climate",
        "Chd.Climate.Api",
        false,
        Libraries: "Chd.MQTT"),
    new(
        "10",
        "Chd Identity Server (Symmetric)",
        "Chd.Identity stores users and roles. Chd.Security signs the token. The office screen reads that token.",
        "http://localhost:3365",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3364", Path.Combine(root, "Security", "Chd.Identity.Api"), Spa: false),
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3366", Path.Combine(root, "Security", "Chd.Office.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Security", "chd.identity.web"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Security", "chd.office.web"), Spa: false),
        ],
        Path.Combine(root, "Security", "chd.identity.web"),
        "http://localhost:3364/api/tables",
        "Chd.Identity.Api",
        true,
        Libraries: "Chd.Security, Chd.Migrations"),
    new(
        "11",
        "Chd Identity Server (Asymmetric RSA)",
        "Chd.Identity.Asymmetric.Api signs the token with the RSA private key. Chd.Office.Asymmetric.Api checks it with the public key only.",
        "http://localhost:3365",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3367", Path.Combine(root, "Security", "Chd.Identity.Asymmetric.Api"), Spa: false, WaitForFile: Path.Combine(root, "Security", "keys", "public.xml")),
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3368", Path.Combine(root, "Security", "Chd.Office.Asymmetric.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Security", "chd.identity.web"), Spa: false, Environment: new Dictionary<string, string> { ["VITE_IDENTITY_API_URL"] = "http://localhost:3367" }),
            new Step("npm", "run dev", Path.Combine(root, "Security", "chd.office.web"), Spa: false, Environment: new Dictionary<string, string> { ["VITE_OFFICE_API_URL"] = "http://localhost:3368" }),
        ],
        Path.Combine(root, "Security", "chd.identity.web"),
        "http://localhost:3367/api/tables",
        "Chd.Identity.Asymmetric.Api",
        true,
        Libraries: "Chd.Security, Chd.Migrations"),
    new(
        "12",
        "Distributed Coordination",
        "Chd.Coordination. Distributed lock, idempotency, and saga with compensation backed by Redis.",
        "http://localhost:3371",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3370", Path.Combine(root, "Coordination", "Chd.Checkout.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Coordination", "chd.checkout.web"), Spa: false),
        ],
        Path.Combine(root, "Coordination", "chd.checkout.web"),
        "http://localhost:3370/api/checkout",
        "Chd.Checkout.Api",
        NeedsPostgres: false,
        Libraries: "Chd.Coordination",
        NeedsRedis: true),
};

var benchmarks = new (string Key, string Title)[]
{
    ("B1", "Distributed Lock (Chd.Coordination)"),
    ("B2", "Idempotency Performance Test"),
    ("B3", "Saga Performance Test"),
    ("B4", "Mixed Workload Test"),
    ("B5", "Run ALL Lock, Idempotency, Saga and Mixed Tests"),
    ("B6", "Mapping Comparison (CHD vs AutoMapper)"),
    ("B7", "Logging Aspect Comparison (CHD vs Castle)"),
    ("B8", "Mediator Comparison (CHD vs MediatR)"),
};

Console.WriteLine("Chd.Tutorials.Launcher");
Console.WriteLine();
Console.WriteLine("Launching Demos");
foreach (var demo in demos)
{
    var libraries = string.IsNullOrWhiteSpace(demo.Libraries) ? "" : $" ({demo.Libraries})";
    Console.WriteLine($"  {demo.Key}. {demo.Title}{libraries}");
}
Console.WriteLine();
Console.WriteLine("Benchmarks");
foreach (var benchmark in benchmarks)
    Console.WriteLine($"  {benchmark.Key}. {benchmark.Title}");
Console.WriteLine();
Console.WriteLine("  0. Exit");
Console.WriteLine();
Console.Write("Select: ");

var choice = Console.ReadLine()?.Trim();
if (choice is not null && choice.StartsWith("B", StringComparison.OrdinalIgnoreCase))
{
    var scenario = choice[1..];
    Chd.LoadTests.Program.Main([scenario]);
    return;
}

var selected = demos.FirstOrDefault(demo => demo.Key == choice);
if (selected == null)
{
    Console.WriteLine("Exiting.");
    return;
}

if (selected.UiDirectory != null)
    EnsureNodeModules(selected.UiDirectory);

if (selected.NeedsPostgres && !await EnsurePostgres(root))
    return;

if (selected.NeedsMinio && !await EnsureMinio(root))
    return;

if (selected.NeedsMongo && !await EnsureMongo(root))
    return;

if (selected.NeedsMessageBrokers && !await EnsureMessageBrokers(root))
    return;

if (selected.NeedsRedis && !await EnsureRedis(root))
    return;

if (selected.PreviousProcess != null)
    StopPrevious(selected.PreviousProcess);

var processes = new List<Process>();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    Stop(processes);
    Environment.Exit(0);
};

try
{
    foreach (var step in selected.Steps)
    {
        processes.Add(Start(step));

        if (step.WaitForFile != null)
        {
            Console.WriteLine($"Waiting for {step.WaitForFile}");
            if (!await WaitForFile(step.WaitForFile, TimeSpan.FromMinutes(3)))
            {
                Console.WriteLine("The RSA public key was not created in 3 minutes. The processes are still running.");
                Console.WriteLine("Read the output above. Press Enter to stop them.");
                Console.ReadLine();
                return;
            }
        }
    }

    Console.WriteLine();
    if (selected.ApiUrl != null)
    {
        Console.WriteLine($"Waiting for {selected.ApiUrl}");
        if (!await WaitUntilReady(selected.ApiUrl, TimeSpan.FromMinutes(3)))
        {
            Console.WriteLine("The API did not answer in 3 minutes. The processes are still running.");
            Console.WriteLine("Read the output above. Press Enter to stop them.");
            Console.ReadLine();
            return;
        }
    }

    Console.WriteLine($"Waiting for {selected.Url}");
    if (!await WaitUntilReady(selected.Url, TimeSpan.FromMinutes(3)))
    {
        Console.WriteLine("The screen did not answer in 3 minutes. The processes are still running.");
        Console.WriteLine("Read the output above. Press Enter to stop them.");
        Console.ReadLine();
        return;
    }

    OpenBrowser(selected.Url);
    Console.WriteLine();
    Console.WriteLine($"Screen: {selected.Url}");
    Console.WriteLine(selected.Summary);
    Console.WriteLine("Press Enter to stop the demo.");
    Console.ReadLine();
}
finally
{
    Stop(processes);
}

static Process Start(Step step)
{
    Console.WriteLine($"Starting {step.File} {step.Arguments}");
    Console.WriteLine($"  {step.Directory}");

    var start = new ProcessStartInfo
    {
        WorkingDirectory = step.Directory,
        UseShellExecute = false,
    };

    if (step.File == "npm")
    {
        start.FileName = "cmd.exe";
        start.Arguments = "/c npm " + step.Arguments;
    }
    else
    {
        start.FileName = step.File;
        start.Arguments = step.Arguments;
    }

    start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
    if (step.Environment != null)
        foreach (var variable in step.Environment)
            start.Environment[variable.Key] = variable.Value;
    if (step.Spa)
    {
        start.Environment["ASPNETCORE_URLS"] = "http://localhost:5088";
        start.Environment["ASPNETCORE_HOSTINGSTARTUPASSEMBLIES"] = "Microsoft.AspNetCore.SpaProxy";
    }

    return Process.Start(start) ?? throw new InvalidOperationException($"Could not start {step.File}.");
}

static void EnsureNodeModules(string uiDirectory)
{
    if (Directory.Exists(Path.Combine(uiDirectory, "node_modules")))
        return;

    Console.WriteLine("Installing the screen packages. This happens once.");
    var install = Process.Start(new ProcessStartInfo
    {
        FileName = "cmd.exe",
        Arguments = "/c npm install",
        WorkingDirectory = uiDirectory,
        UseShellExecute = false,
    }) ?? throw new InvalidOperationException("Could not start npm install.");

    install.WaitForExit();
    if (install.ExitCode != 0)
        throw new InvalidOperationException("npm install failed. Install Node.js and run this demo again.");
}

static async Task<bool> EnsurePostgres(string root)
{
    if (!await EnsureDocker())
        return false;

    var composeFile = Path.Combine(root, "Workflow", "Chd.Workflow.Sample", "docker-compose.yml");
    if (!File.Exists(composeFile))
    {
        Console.WriteLine("The PostgreSQL compose file was not found.");
        Console.WriteLine(composeFile);
        return false;
    }

    var composeDirectory = Path.GetDirectoryName(composeFile)!;
    Console.WriteLine("Starting PostgreSQL...");
    var (code, output) = await RunProcess(
        "docker",
        $"compose -f \"{composeFile}\" up -d",
        composeDirectory,
        TimeSpan.FromMinutes(5));
    if (code != 0)
    {
        Console.WriteLine("Docker could not start PostgreSQL.");
        Console.WriteLine(output);
        return false;
    }

    if (!await WaitForPort(3333, TimeSpan.FromMinutes(2)))
    {
        Console.WriteLine("PostgreSQL did not accept connections on port 3333.");
        return false;
    }

    return true;
}

static async Task<bool> EnsureRedis(string root)
{
    using (var client = new System.Net.Sockets.TcpClient())
    {
        try
        {
            await client.ConnectAsync("127.0.0.1", 3334);
            return true;
        }
        catch (System.Net.Sockets.SocketException)
        {
        }
    }

    if (!await EnsureDocker())
        return false;

    var composeFile = Path.Combine(root, "docker-compose.monitoring.yml");
    Console.WriteLine("Starting Redis...");
    var (code, output) = await RunProcess(
        "docker",
        $"compose -f \"{composeFile}\" up -d redis",
        root,
        TimeSpan.FromMinutes(5));
    if (code != 0)
    {
        Console.WriteLine("Docker could not start Redis.");
        Console.WriteLine(output);
        return false;
    }

    if (!await WaitForPort(3334, TimeSpan.FromMinutes(2)))
    {
        Console.WriteLine("Redis did not accept connections on port 3334.");
        return false;
    }

    return true;
}

static async Task<bool> EnsureMongo(string root)
{
    if (!await EnsureDocker())
        return false;

    var composeFile = Path.Combine(root, "NoSql", "Chd.Notes.Api", "docker-compose.yml");
    var composeDirectory = Path.GetDirectoryName(composeFile)!;
    Console.WriteLine("Starting MongoDB...");
    var (code, output) = await RunProcess(
        "docker",
        $"compose -f \"{composeFile}\" up -d",
        composeDirectory,
        TimeSpan.FromMinutes(5));
    if (code != 0)
    {
        Console.WriteLine("Docker could not start MongoDB.");
        Console.WriteLine(output);
        return false;
    }

    return true;
}

static async Task<bool> EnsureMessageBrokers(string root)
{
    if (!await EnsureDocker())
        return false;

    var composeFile = Path.Combine(root, "MessageBrokers", "Chd.Dispatch.Api", "docker-compose.yml");
    var composeDirectory = Path.GetDirectoryName(composeFile)!;
    Console.WriteLine("Starting Kafka and RabbitMQ...");
    var (code, output) = await RunProcess(
        "docker",
        $"compose -f \"{composeFile}\" up -d",
        composeDirectory,
        TimeSpan.FromMinutes(5));
    if (code != 0)
    {
        Console.WriteLine("Docker could not start Kafka and RabbitMQ.");
        Console.WriteLine(output);
        return false;
    }

    return true;
}

static async Task<bool> EnsureMinio(string root)
{
    if (!await EnsureDocker())
        return false;

    var composeFile = Path.Combine(root, "ObjectStorage", "Chd.Gallery.Api", "docker-compose.yml");
    var composeDirectory = Path.GetDirectoryName(composeFile)!;
    Console.WriteLine("Starting MinIO...");
    var (code, output) = await RunProcess(
        "docker",
        $"compose -f \"{composeFile}\" up -d",
        composeDirectory,
        TimeSpan.FromMinutes(5));
    if (code != 0)
    {
        Console.WriteLine("Docker could not start MinIO.");
        Console.WriteLine(output);
        return false;
    }

    return true;
}

static async Task<bool> EnsureDocker()
{
    try
    {
        var state = await CheckDocker();
        if (state == DockerState.Ready)
            return true;

        if (state == DockerState.NotInstalled)
        {
            if (!await TryInstallDockerDesktop())
            {
                Console.WriteLine("Docker Desktop is not installed. Install Docker Desktop and run the demo again.");
                Console.WriteLine("https://docs.docker.com/get-docker/");
                return false;
            }
        }

        if (await CheckDocker() == DockerState.Ready)
            return true;

        Console.WriteLine("Docker Desktop is closed. Opening it...");
        if (!StartDockerDesktop())
        {
            Console.WriteLine("Docker Desktop could not be opened. Start Docker Desktop and run the demo again.");
            return false;
        }

        Console.WriteLine("Waiting for Docker Desktop...");
        var deadline = DateTime.UtcNow.AddMinutes(3);
        while (DateTime.UtcNow < deadline)
        {
            if (await CheckDocker() == DockerState.Ready)
                return true;
            await Task.Delay(TimeSpan.FromSeconds(3));
        }

        Console.WriteLine("Docker Desktop did not become ready. Open it, wait until it is running, and run the demo again.");
        return false;
    }
    catch (Exception ex)
    {
        Console.WriteLine("Docker could not be started.");
        Console.WriteLine(ex.Message);
        return false;
    }
}

static async Task<bool> TryInstallDockerDesktop()
{
    Console.WriteLine("Docker Desktop is not installed. Installing it...");
    try
    {
        var (code, output) = await RunProcess(
            "powershell",
            "-NoProfile -Command \"Start-Process winget -Verb RunAs -Wait -ArgumentList 'install -e --id Docker.DockerDesktop --accept-package-agreements --accept-source-agreements'\"",
            Environment.CurrentDirectory,
            TimeSpan.FromMinutes(20));
        if (code != 0)
            Console.WriteLine(output);
        return FindDockerDesktop() != null;
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.Message);
        return false;
    }
}

static bool StartDockerDesktop()
{
    var exe = FindDockerDesktop();
    if (exe == null)
        return false;

    Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
    return true;
}

static string? FindDockerDesktop()
{
    var candidates = new[]
    {
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Docker", "Docker", "Docker Desktop.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Docker", "Docker", "Docker Desktop.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Docker", "Docker Desktop.exe"),
    };
    return candidates.FirstOrDefault(File.Exists);
}

static async Task<DockerState> CheckDocker()
{
    try
    {
        var (code, _) = await RunProcess("docker", "info", Environment.CurrentDirectory, TimeSpan.FromSeconds(20));
        if (code == 0)
            return DockerState.Ready;

        return FindDockerDesktop() == null ? DockerState.NotInstalled : DockerState.NotRunning;
    }
    catch (Exception)
    {
        return FindDockerDesktop() == null ? DockerState.NotInstalled : DockerState.NotRunning;
    }
}

static async Task<bool> WaitForPort(int port, TimeSpan timeout)
{
    var deadline = DateTime.UtcNow + timeout;
    while (DateTime.UtcNow < deadline)
    {
        try
        {
            using var client = new System.Net.Sockets.TcpClient();
            await client.ConnectAsync("127.0.0.1", port);
            return true;
        }
        catch
        {
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }

    return false;
}

static async Task<(int ExitCode, string Output)> RunProcess(
    string fileName,
    string arguments,
    string workingDirectory,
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

    try
    {
        process.Start();
    }
    catch (Exception ex)
    {
        return (-1, ex.Message);
    }

    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    using var timeoutCts = new CancellationTokenSource(timeout);
    try
    {
        await process.WaitForExitAsync(timeoutCts.Token);
    }
    catch (OperationCanceledException)
    {
        try { process.Kill(entireProcessTree: true); } catch { /* already exited */ }
        return (-1, $"'{fileName} {arguments}' timed out.");
    }

    return (process.ExitCode, ((await stdout) + (await stderr)).Trim());
}

static async Task<bool> WaitForFile(string path, TimeSpan timeout)
{
    var deadline = DateTime.UtcNow + timeout;
    while (DateTime.UtcNow < deadline)
    {
        if (File.Exists(path))
            return true;

        await Task.Delay(TimeSpan.FromMilliseconds(500));
    }

    return false;
}
static async Task<bool> WaitUntilReady(string url, TimeSpan timeout)
{
    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    var deadline = DateTime.UtcNow + timeout;
    while (DateTime.UtcNow < deadline)
    {
        try
        {
            using var response = await client.GetAsync(url);
            if ((int)response.StatusCode < 500)
                return true;
        }
        catch (HttpRequestException)
        {
        }
        catch (TaskCanceledException)
        {
        }

        await Task.Delay(TimeSpan.FromSeconds(2));
    }

    return false;
}

static void OpenBrowser(string url)
{
    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}

static void StopPrevious(string processName)
{
    var running = Process.GetProcessesByName(processName);
    if (running.Length == 0)
        return;

    Console.WriteLine($"Stopping the previous {processName} so the database can be created.");
    foreach (var process in running)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "taskkill",
            Arguments = $"/PID {process.Id} /T /F",
            UseShellExecute = false,
            CreateNoWindow = true,
        })?.WaitForExit();
    }

    var deadline = DateTime.UtcNow.AddSeconds(15);
    while (DateTime.UtcNow < deadline && Process.GetProcessesByName(processName).Length > 0)
        Thread.Sleep(300);
}

static void Stop(List<Process> processes)
{
    foreach (var process in processes)
    {
        try
        {
            if (process.HasExited)
                continue;

            Process.Start(new ProcessStartInfo
            {
                FileName = "taskkill",
                Arguments = $"/PID {process.Id} /T /F",
                UseShellExecute = false,
                CreateNoWindow = true,
            })?.WaitForExit();
        }
        catch (InvalidOperationException)
        {
        }
    }
}

static string FindRepoRoot()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory != null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "Chd.Tutorials.slnx")))
            return directory.FullName;

        directory = directory.Parent;
    }

    throw new InvalidOperationException("Run Chd.Tutorials.Launcher from the Examples repository.");
}

sealed record Demo(string Key, string Title, string Summary, string Url, Step[] Steps, string? UiDirectory, string? ApiUrl = null, string? PreviousProcess = null, bool NeedsPostgres = true, bool NeedsMinio = false, bool NeedsMongo = false, string? Libraries = null, bool NeedsMessageBrokers = false, bool NeedsRedis = false);
sealed record Step(string File, string Arguments, string Directory, bool Spa, string? WaitForFile = null, IReadOnlyDictionary<string, string>? Environment = null);

enum DockerState
{
    Ready,
    NotInstalled,
    NotRunning,
}
