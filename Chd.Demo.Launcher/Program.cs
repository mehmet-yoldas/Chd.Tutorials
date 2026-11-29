using System.Diagnostics;
using System.Net.Http;

var root = FindRepoRoot();
var demos = new Demo[]
{
    new(
        "1",
        "Workflow",
        "Chd.Workflow. The API starts the screen.",
        "http://localhost:5088",
        [
            new Step("dotnet", "run", Path.Combine(root, "Workflow", "Chd.Workflow.Sample"), Spa: true),
        ],
        Path.Combine(root, "Workflow", "chd-workflow-sample-ui")),
    new(
        "2",
        "Point of Sale",
        "Chd.AutoUI. The API and the screen start together.",
        "http://localhost:4000",
        [
            new Step("dotnet", "run --launch-profile http", Path.Combine(root, "Chd.Pos.Api"), Spa: false),
            new Step("npm", "run dev", Path.Combine(root, "chd.pos.web"), Spa: false),
        ],
        Path.Combine(root, "chd.pos.web")),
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

    if (step.Spa)
    {
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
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

sealed record Demo(string Key, string Title, string Summary, string Url, Step[] Steps, string? UiDirectory);
sealed record Step(string File, string Arguments, string Directory, bool Spa);
