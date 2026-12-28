using System.Diagnostics;

namespace Chd.LoadTests;

public static class MonitoringHelper
{
    public static bool IsMonitoringStackRunning()
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = "ps --filter name=chd-grafana --format {{.Names}}",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            return output.Contains("chd-grafana");
        }
        catch
        {
            return false;
        }
    }

    public static bool IsDockerRunning()
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = "ps",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            process.WaitForExit();

            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool StartMonitoringStack(string solutionDirectory)
    {
        try
        {
            Console.WriteLine("[INFO] Starting monitoring stack...");
            Console.WriteLine("       This may take 10-15 seconds...");
            Console.WriteLine();

            var composeFile = Path.Combine(solutionDirectory, "docker-compose.monitoring.yml");

            if (!File.Exists(composeFile))
            {
                Console.WriteLine($"[ERROR] docker-compose.monitoring.yml not found at: {composeFile}");
                return false;
            }

            RemoveStoppedStackContainers();

            var (ok, error) = RunComposeUp(composeFile, "en");
            if (ok)
            {
                Console.WriteLine("[SUCCESS] Monitoring stack started!");
                Console.WriteLine("          - Grafana:    http://localhost:3347 (admin / admin)");
                Console.WriteLine("          - Prometheus: http://localhost:3346");
                Console.WriteLine();
                WaitUntilGrafanaReady();
                return true;
            }

            Console.WriteLine("[ERROR] Failed to start monitoring stack:");
            Console.WriteLine(error);
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Exception while starting monitoring stack: {ex.Message}");
            return false;
        }
    }

    private static (bool Ok, string Error) RunComposeUp(string composeFile, string language)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "docker",
                Arguments = $"compose -f \"{composeFile}\" up -d --pull missing redis prometheus grafana",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };
        process.StartInfo.Environment["CHD_DASHBOARD_LANG"] = language;

        var log = new System.Text.StringBuilder();
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            log.AppendLine(e.Data);
            Console.WriteLine("   " + e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            log.AppendLine(e.Data);
            Console.WriteLine("   " + e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit(180_000))
        {
            try { process.Kill(entireProcessTree: true); } catch { /* ignore */ }
            return (false, "docker compose timed out after 3 minutes.\n" + log);
        }

        return process.ExitCode == 0
            ? (true, log.ToString())
            : (false, log.ToString());
    }

    private static void WaitUntilGrafanaReady()
    {
        Console.WriteLine("[INFO] Waiting for Grafana on http://localhost:3347 ...");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        for (var i = 0; i < 45; i++)
        {
            try
            {
                var response = http.GetAsync("http://localhost:3347/api/health").GetAwaiter().GetResult();
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("[INFO] Grafana is ready. Login: admin / admin");
                    Console.WriteLine();
                    return;
                }
            }
            catch
            {
                // still starting
            }

            Thread.Sleep(1000);
        }

        Console.WriteLine("[WARNING] Grafana did not answer /api/health yet. Open http://localhost:3347 anyway.");
        Console.WriteLine();
    }

    private static readonly string[] StackContainers = ["chd-redis", "chd-prometheus", "chd-grafana", "chd-node-exporter"];

    /// <summary>
    /// A stopped container keeps its name. Compose then refuses to create the Grafana stack, and the dashboard is never opened.
    /// </summary>
    private static void RemoveStoppedStackContainers()
    {
        foreach (var name in StackContainers)
        {
            var status = ContainerStatus(name);
            if (status is not ("exited" or "created" or "dead"))
                continue;

            var remove = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = $"rm {name}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            remove.Start();
            remove.WaitForExit();
        }
    }

    private static string? ContainerStatus(string name)
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = $"inspect --format {{{{.State.Status}}}} {name}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 ? output.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Asks for the dashboard language before the dashboard is opened.
    /// Enter keeps English; returns "tr" only for 2, tr or t.
    /// </summary>
    public static string AskDashboardLanguage()
    {
        if (Console.IsInputRedirected)
        {
            return "en";
        }

        const int timeoutSeconds = 5;
        var previousColor = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = ConsoleColor.Green;
            var sw = Stopwatch.StartNew();
            var lastShown = -1;

            while (sw.Elapsed.TotalSeconds < timeoutSeconds)
            {
                var remaining = Math.Max(1, timeoutSeconds - (int)sw.Elapsed.TotalSeconds);
                if (remaining != lastShown)
                {
                    lastShown = remaining;
                    Console.Write($"\rDashboard language / Pano dili [1] English (default) [2] Turkce ({remaining}s): ");
                }

                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true);
                    if (key.Key == ConsoleKey.Enter)
                    {
                        Console.WriteLine("English");
                        return "en";
                    }

                    var ch = char.ToLowerInvariant(key.KeyChar);
                    if (ch is '2' or 't')
                    {
                        Console.WriteLine("Turkce");
                        return "tr";
                    }

                    if (ch is '1' or 'e')
                    {
                        Console.WriteLine("English");
                        return "en";
                    }
                }

                Thread.Sleep(50);
            }

            Console.WriteLine("\rDashboard language / Pano dili [1] English (default) [2] Turkce (0s): English   ");
            return "en";
        }
        finally
        {
            Console.ForegroundColor = previousColor;
        }
    }

    /// <summary>
    /// Returns the dashboard language ("en" or "tr") that the running chd-grafana container mounts.
    /// The old dashboards folder and dashboards-i18n/en count as English.
    /// </summary>
    public static string GetCurrentDashboardLanguage()
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = "inspect --format \"{{range .Mounts}}{{.Destination}}={{.Source}} {{end}}\" chd-grafana",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            foreach (var mount in output.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!mount.StartsWith("/etc/grafana/provisioning/dashboards=", StringComparison.Ordinal))
                    continue;

                var source = mount[(mount.IndexOf('=') + 1)..].Replace('\\', '/').TrimEnd('/');
                return source.EndsWith("/dashboards-i18n/tr", StringComparison.OrdinalIgnoreCase) ? "tr" : "en";
            }
        }
        catch
        {
            // fall through to the default
        }

        return "en";
    }

    /// <summary>
    /// Recreates only the Grafana container with the dashboards of the chosen language
    /// when it differs from the language the running container mounts.
    /// </summary>
    public static void ApplyDashboardLanguage(string solutionDirectory, string language)
    {
        var current = GetCurrentDashboardLanguage();
        if (current == language)
        {
            Console.WriteLine($"[INFO] Grafana dashboard language: {(language == "tr" ? "Turkce" : "English")}");
            Console.WriteLine();
            return;
        }

        var composeFile = Path.Combine(solutionDirectory, "docker-compose.monitoring.yml");
        var (ok, error) = RecreateGrafana(composeFile, language);
        if (ok)
        {
            Console.WriteLine($"[INFO] Grafana dashboard language: {(language == "tr" ? "Turkce" : "English")}");
            Console.WriteLine();
            WaitUntilGrafanaReady();
        }
        else
        {
            Console.WriteLine("[WARNING] Could not switch the Grafana dashboard language:");
            Console.WriteLine(error);
            Console.WriteLine();
        }
    }

    private static (bool Ok, string Error) RecreateGrafana(string composeFile, string language)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "docker",
                Arguments = $"compose -f \"{composeFile}\" up -d --no-deps --force-recreate grafana",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }
        };
        process.StartInfo.Environment["CHD_DASHBOARD_LANG"] = language;

        process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(180_000))
        {
            try { process.Kill(entireProcessTree: true); } catch { /* ignore */ }
            return (false, "docker compose timed out after 3 minutes.");
        }

        var log = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
        return process.ExitCode == 0 ? (true, log) : (false, log);
    }

    public static string DashboardUrl(string uid) =>
        $"http://localhost:3347/d/{uid}?from=now-15m&to=now&refresh=5s";

    public static void OpenGrafanaDashboard(string uid)
    {
        var url = DashboardUrl(uid);
        try
        {
            
            // Windows
            if (OperatingSystem.IsWindows())
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            // macOS
            else if (OperatingSystem.IsMacOS())
            {
                Process.Start("open", url);
            }
            // Linux
            else if (OperatingSystem.IsLinux())
            {
                Process.Start("xdg-open", url);
            }
            
            Console.WriteLine($"[INFO] Opening Grafana dashboard in browser...");
            Console.WriteLine($"       URL: {url}");
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[WARNING] Could not open browser: {ex.Message}");
            Console.WriteLine($"          Please open manually: {url}");
            Console.WriteLine();
        }
    }

    public static string GetSolutionDirectory()
    {
        // Start from current directory and go up to find solution
        var currentDir = AppContext.BaseDirectory;
        var dir = new DirectoryInfo(currentDir);

        while (dir != null)
        {
            // Check if docker-compose.monitoring.yml exists
            if (File.Exists(Path.Combine(dir.FullName, "docker-compose.monitoring.yml")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        // Fallback: assume we're in Chd.LoadTests, so go up one level
        return Path.GetFullPath(Path.Combine(currentDir, ".."));
    }

    public static bool AreDockerImagesDownloaded()
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = "images --format {{.Repository}}:{{.Tag}}",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            // Check if required images exist
            var hasRedis = output.Contains("redis:7-alpine") || output.Contains("redis:7");
            var hasPrometheus = output.Contains("prom/prometheus");
            var hasGrafana = output.Contains("grafana/grafana");

            return hasRedis && hasPrometheus && hasGrafana;
        }
        catch
        {
            return false;
        }
    }

    public static List<string> GetMissingImages()
    {
        var missing = new List<string>();

        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "docker",
                    Arguments = "images --format {{.Repository}}:{{.Tag}}",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            if (!output.Contains("redis:7")) missing.Add("Redis 7");
            if (!output.Contains("prom/prometheus")) missing.Add("Prometheus");
            if (!output.Contains("grafana/grafana")) missing.Add("Grafana");
        }
        catch
        {
            missing.AddRange(new[] { "Redis 7", "Prometheus", "Grafana" });
        }

        return missing;
    }

    public static bool StartMonitoringStackWithProgress(string solutionDirectory)
    {
        try
        {
            Console.WriteLine("📥 [FIRST-TIME SETUP] Downloading Docker images...");
            Console.WriteLine();
            Console.WriteLine("   This will download:");
            Console.WriteLine("   • Redis 7 Alpine (~10 MB)");
            Console.WriteLine("   • Prometheus Latest (~100 MB)");
            Console.WriteLine("   • Grafana Latest (~150 MB)");
            Console.WriteLine("   • Node Exporter (~10 MB)");
            Console.WriteLine();
            Console.WriteLine("   Estimated time: 2-5 minutes (depending on your connection)");
            Console.WriteLine("   Images will be cached for future use.");
            Console.WriteLine();
            Console.WriteLine("   Starting download...");
            Console.WriteLine();

            var composeFile = Path.Combine(solutionDirectory, "docker-compose.monitoring.yml");

            RemoveStoppedStackContainers();

            var (ok, error) = RunComposeUp(composeFile, "en");
            if (ok)
            {
                Console.WriteLine();
                Console.WriteLine("✅ [SETUP COMPLETE] Redis, Prometheus, Grafana are up.");
                Console.WriteLine();
                WaitUntilGrafanaReady();
                return true;
            }

            Console.WriteLine();
            Console.WriteLine("❌ [ERROR] Failed to start monitoring stack");
            Console.WriteLine(error);
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ [ERROR] Exception: {ex.Message}");
            return false;
        }
    }
}
