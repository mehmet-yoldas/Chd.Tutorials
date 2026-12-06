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
            new Step("dotnet", "run --urls http://localhost:5218", Path.Combine(root, "Chd.Pos.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "chd.pos.web"), Spa: false),
        ],
        Path.Combine(root, "chd.pos.web"),
        "http://localhost:5218/api/metadata",
        "Chd.Pos.Api"),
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
        "Chd.Purchasing.Workflow"),
    new(
        "4",
        "Media gallery",
        "Chd.Min.IO. Image pipeline, plain files, resize on read, versioned replace and delete, and a local folder.",
        "http://localhost:3349",
        [
            new Step("dotnet", "run --no-launch-profile --urls http://localhost:3348", Path.Combine(root, "Gallery", "Chd.Gallery.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "Gallery", "chd.gallery.web"), Spa: false),
        ],
        Path.Combine(root, "Gallery", "chd.gallery.web"),
        "http://localhost:3348/api/media",
        "Chd.Gallery.Api",
        false,
        true),
};

Console.WriteLine("Chd.Demo.Launcher");
Console.WriteLine();
Console.WriteLine("Pick a demo. This program starts every project that demo needs, then opens the screen.");
Console.WriteLine();
foreach (var demo in demos)
    Console.WriteLine($"  {demo.Key}. {demo.Title}");
Console.WriteLine("  0. Exit");
Console.WriteLine();
Console.Write("Select demo: ");

var choice = Console.ReadLine()?.Trim();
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
        processes.Add(Start(step));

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
    switch (await CheckDocker())
    {
        case DockerState.NotInstalled:
            Console.WriteLine("Docker is not installed. Install Docker Desktop and run the demo again.");
            Console.WriteLine("https://docs.docker.com/get-docker/");
            return false;
        case DockerState.NotRunning:
            Console.WriteLine("Docker is installed, but it is not running. Start Docker Desktop and run the demo again.");
            return false;
    }

    var composeFile = Path.Combine(root, "Workflow", "Chd.Workflow.Sample", "docker-compose.yml");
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

    return true;
}

static async Task<bool> EnsureMinio(string root)
{
    switch (await CheckDocker())
    {
        case DockerState.NotInstalled:
            Console.WriteLine("Docker is not installed. Install Docker Desktop and run the demo again.");
            Console.WriteLine("https://docs.docker.com/get-docker/");
            return false;
        case DockerState.NotRunning:
            Console.WriteLine("Docker is installed, but it is not running. Start Docker Desktop and run the demo again.");
            return false;
    }

    var composeFile = Path.Combine(root, "Gallery", "Chd.Gallery.Api", "docker-compose.yml");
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

static async Task<DockerState> CheckDocker()
{
    try
    {
        var (code, output) = await RunProcess("docker", "info", Environment.CurrentDirectory, TimeSpan.FromSeconds(20));
        if (code == 0)
            return DockerState.Ready;

        if (output.Contains("not recognized", StringComparison.OrdinalIgnoreCase) ||
            output.Contains("No such file", StringComparison.OrdinalIgnoreCase))
            return DockerState.NotInstalled;

        return DockerState.NotRunning;
    }
    catch (System.ComponentModel.Win32Exception)
    {
        return DockerState.NotInstalled;
    }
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

    process.Start();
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

    throw new InvalidOperationException("Run Chd.Demo.Launcher from the Chd.Tutorials repository.");
}

sealed record Demo(string Key, string Title, string Summary, string Url, Step[] Steps, string? UiDirectory, string? ApiUrl = null, string? PreviousProcess = null, bool NeedsPostgres = true, bool NeedsMinio = false);
sealed record Step(string File, string Arguments, string Directory, bool Spa);

enum DockerState
{
    Ready,
    NotInstalled,
    NotRunning,
}
