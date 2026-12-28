using NBomber.CSharp;
using NBomber.Plugins.Network.Ping;
using Chd.Coordination;
using Chd.Coordination.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Chd.Coordination.Abstractions;
using StackExchange.Redis;

namespace Chd.LoadTests;

public class Program
{
    private static PrometheusServer? _prometheusServer;

    public static void Main(string[] args)
    {
        Console.WriteLine("===========================================");
        Console.WriteLine("CHD Coordination - Load Tests with NBomber");
        Console.WriteLine("===========================================");
        Console.WriteLine();

        var choice = SelectScenario(args);
        if (choice is not ("1" or "2" or "3" or "4" or "5" or "6" or "7" or "8"))
        {
            Console.WriteLine("Invalid choice. Exiting...");
            return;
        }

        var dashboardUid = DashboardFor(choice);
        CheckAndStartMonitoring(dashboardUid);

        _prometheusServer = new PrometheusServer(port: 9091);
        _prometheusServer.Start();
        Console.WriteLine("[INFO] Prometheus metrics available at: http://localhost:9091/metrics");
        Console.WriteLine();
        // Ask the dashboard language every time, even when the monitoring stack was already running.
        if (MonitoringHelper.IsMonitoringStackRunning())
        {
            var language = MonitoringHelper.AskDashboardLanguage();
            MonitoringHelper.ApplyDashboardLanguage(MonitoringHelper.GetSolutionDirectory(), language);
        }

        MonitoringHelper.OpenGrafanaDashboard(dashboardUid);

        try
        {
            PrometheusMetrics.ActiveTests.Inc();

            switch (choice)
            {
                case "1":
                    RunLockTest();
                    break;
                case "2":
                    RunIdempotencyTest();
                    break;
                case "3":
                    RunSagaTest();
                    break;
                case "4":
                    RunMixedTest();
                    break;
                case "5":
                    RunAllTests();
                    break;
                case "6":
                    MappingComparisonTest.Run();
                    break;
                case "7":
                    LoggingComparisonTest.Run();
                    break;
                case "8":
                    MediatorComparisonTest.Run();
                    break;
                default:
                    Console.WriteLine("Invalid choice. Exiting...");
                    break;
            }

            // Test completed - keep server running so user can check Grafana
            if (choice is "1" or "2" or "3" or "4" or "5" or "6" or "7" or "8")
            {
                Console.WriteLine();
                Console.WriteLine("========================================");
                Console.WriteLine("   ✅ Test Completed Successfully!");
                Console.WriteLine("========================================");
                Console.WriteLine();
                Console.WriteLine("📊 View your results:");
                Console.WriteLine($"   • Grafana Dashboard: {MonitoringHelper.DashboardUrl(dashboardUid)} (admin / admin)");
                Console.WriteLine("   • Prometheus Metrics: http://localhost:9091/metrics");
                Console.WriteLine("   • NBomber HTML Report: Check the reports folder");
                Console.WriteLine();
                Console.WriteLine("💡 PrometheusServer is still running so you can explore metrics in Grafana.");
                Console.WriteLine("   Take your time to analyze the dashboard!");
                Console.WriteLine();
                Console.Write("Press any key to exit...");
                Console.ReadKey();
                Console.WriteLine();
            }
        }
        finally
        {
            PrometheusMetrics.ActiveTests.Dec();
            Console.WriteLine("\n[INFO] Shutting down PrometheusServer...");
            _prometheusServer?.Stop();
            Console.WriteLine("[INFO] Cleanup completed. Goodbye!");
        }
    }

    private static void RunLockTest()
    {
        Console.WriteLine("\n[Running] Distributed Lock Load Test (Chd.Coordination)...\n");
        Console.WriteLine("   Same 50 ms work, two lock types:");
        Console.WriteLine("   • Own key: each request takes a separate lock and waits for nobody.");
        Console.WriteLine("   • Shared key: every request waits on the same lock.");
        Console.WriteLine();

        ThreadPool.SetMinThreads(64, 64);
        var serviceProvider = CreateServiceProvider();
        WarmUpLock(serviceProvider);

        NBomber.Contracts.ScenarioProps CreateLockScenario(string scenarioName, string contention, bool sharedKey)
        {
            return Scenario.Create(scenarioName, async context =>
            {
                PrometheusMetrics.LockOperations.WithLabels("started", contention).Inc();

                var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
                var resourceId = sharedKey
                    ? "resource:shared"
                    : $"resource:{context.ScenarioInfo.InstanceNumber}";

                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    await coordinator.Lock.RunAsync(
                        resourceId,
                        ttl: TimeSpan.FromSeconds(2),
                        action: async ct =>
                        {
                            await Task.Delay(50, ct);
                        }
                    );

                    stopwatch.Stop();
                    PrometheusMetrics.LockOperations.WithLabels("success", contention).Inc();
                    PrometheusMetrics.LockLatency.WithLabels(contention).Observe(stopwatch.Elapsed.TotalSeconds);
                    PrometheusMetrics.OperationLatency.WithLabels("lock").Observe(stopwatch.Elapsed.TotalSeconds);
                    return Response.Ok();
                }
                catch (Exception ex)
                {
                    stopwatch.Stop();
                    PrometheusMetrics.LockOperations.WithLabels("failed", contention).Inc();
                    Console.WriteLine($"Lock failed ({contention}): {ex.Message}");
                    return Response.Fail();
                }
            })
            .WithoutWarmUp()
            .WithLoadSimulations(
                Simulation.KeepConstant(copies: 4, during: TimeSpan.FromSeconds(60))
            );
        }

        NBomberRunner
            .RegisterScenarios(
                CreateLockScenario("lock_own_key", "own-key", sharedKey: false),
                CreateLockScenario("lock_shared_key", "shared-key", sharedKey: true))
            .Run();

        Console.WriteLine("\n[Completed] Lock test finished. Check HTML report.\n");
    }

    private static void WarmUpLock(ServiceProvider serviceProvider)
    {
        try
        {
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            coordinator.Lock.RunAsync(
                    "resource:warmup",
                    TimeSpan.FromSeconds(3),
                    async ct => await Task.Delay(10, ct))
                .GetAwaiter()
                .GetResult();
            PrometheusMetrics.LockOperations.WithLabels("success", "own-key").Inc();
            Console.WriteLine("   Redis lock is ready.");
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            PrometheusMetrics.LockOperations.WithLabels("failed", "own-key").Inc();
            Console.WriteLine($"   Redis lock warmup failed: {ex.Message}");
            Console.WriteLine("   Grafana will still show started/failed counts. Check that Redis is on localhost:3334.");
            Console.WriteLine();
        }
    }

    private static void WarmUpIdempotency(ServiceProvider serviceProvider)
    {
        try
        {
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            var finished = coordinator.Idempotency.RunAsync(
                    "payment:warmup",
                    TimeSpan.FromMinutes(1),
                    async () => await Task.Delay(10))
                .Wait(TimeSpan.FromSeconds(5));
            if (!finished)
            {
                PrometheusMetrics.IdempotencyOperations.WithLabels("failed").Inc();
                Console.WriteLine("   Redis idempotency did not answer in 5 seconds.");
                Console.WriteLine();
                return;
            }

            PrometheusMetrics.IdempotencyOperations.WithLabels("success").Inc();
            Console.WriteLine("   Redis idempotency is ready.");
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            PrometheusMetrics.IdempotencyOperations.WithLabels("failed").Inc();
            Console.WriteLine($"   Redis idempotency warmup failed: {ex.GetBaseException().Message}");
            Console.WriteLine();
        }
    }

    private static void RunIdempotencyTest()
    {
        Console.WriteLine("\n[Running] Idempotency Load Test...\n");
        Console.WriteLine("   60 seconds, 8 calls at a time.");
        Console.WriteLine("   The same payment number is sent again. The first call does the work. The next calls read the Redis record.");
        Console.WriteLine();

        ThreadPool.SetMinThreads(64, 64);
        var serviceProvider = CreateServiceProvider();
        WarmUpIdempotency(serviceProvider);

        var scenario = Scenario.Create("idempotency_test", async context =>
        {
            PrometheusMetrics.IdempotencyOperations.WithLabels("started").Inc();
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            var operationId = $"payment:{context.ScenarioInfo.InstanceNumber}";

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                await coordinator.Idempotency.RunAsync(
                    operationId,
                    ttl: TimeSpan.FromMinutes(5),
                    action: async () =>
                    {
                        await Task.Delay(30); // Simulate payment processing
                    }
                );

                stopwatch.Stop();

                // Record metrics
                PrometheusMetrics.IdempotencyOperations.WithLabels("success").Inc();
                PrometheusMetrics.IdempotencyLatency.Observe(stopwatch.Elapsed.TotalSeconds);
                PrometheusMetrics.OperationLatency.WithLabels("idempotency").Observe(stopwatch.Elapsed.TotalSeconds);

                return Response.Ok();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                PrometheusMetrics.IdempotencyOperations.WithLabels("failed").Inc();
                Console.WriteLine($"Idempotency failed: {ex.Message}");
                return Response.Fail();
            }
        })
        .WithoutWarmUp()
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: 8, during: TimeSpan.FromSeconds(60))
        );

        NBomberRunner
            .RegisterScenarios(scenario)
            .Run();

        Console.WriteLine("\n[Completed] Idempotency test finished. Check HTML report.\n");
    }

    private static void RunSagaTest()
    {
        Console.WriteLine("\n[Running] Saga Load Test...\n");

        var serviceProvider = CreateServiceProvider();

        var scenario = Scenario.Create("saga_test", async context =>
        {
            PrometheusMetrics.SagaOperations.WithLabels("started").Inc();
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            var sagaId = $"order:{context.ScenarioInfo.InstanceNumber}";

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                await coordinator.Saga.RunAsync(sagaId, async saga =>
                {
                    await saga.Step("reserve-inventory", async () =>
                    {
                        await Task.Delay(20); // Simulate reserve inventory
                    });

                    await saga.Step("charge-payment", async () =>
                    {
                        await Task.Delay(30); // Simulate charge payment
                    });

                    await saga.Step("create-shipment", async () =>
                    {
                        await Task.Delay(25); // Simulate create shipment
                    });
                });

                stopwatch.Stop();

                // Record metrics
                PrometheusMetrics.SagaOperations.WithLabels("success").Inc();
                PrometheusMetrics.SagaLatency.Observe(stopwatch.Elapsed.TotalSeconds);
                PrometheusMetrics.OperationLatency.WithLabels("saga").Observe(stopwatch.Elapsed.TotalSeconds);

                return Response.Ok();
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                PrometheusMetrics.SagaOperations.WithLabels("failed").Inc();
                Console.WriteLine($"Saga failed: {ex.Message}");
                return Response.Fail();
            }
        })
        .WithoutWarmUp()
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: 10, during: TimeSpan.FromMinutes(2))
        );

        NBomberRunner
            .RegisterScenarios(scenario)
            .Run();

        Console.WriteLine("\n[Completed] Saga test finished. Check HTML report.\n");
    }

    private static void RunMixedTest()
    {
        Console.WriteLine("\n[Running] Mixed Workload Test...\n");

        var serviceProvider = CreateServiceProvider();

        var lockScenario = Scenario.Create("mixed_lock", async context =>
        {
            PrometheusMetrics.LockOperations.WithLabels("started", "own-key").Inc();
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            var resourceId = $"resource:{context.ScenarioInfo.InstanceNumber}";

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                await coordinator.Lock.RunAsync(
                    resourceId,
                    ttl: TimeSpan.FromSeconds(5),
                    action: async ct => await Task.Delay(50, ct)
                );
                stopwatch.Stop();
                PrometheusMetrics.LockOperations.WithLabels("success", "own-key").Inc();
                PrometheusMetrics.LockLatency.WithLabels("own-key").Observe(stopwatch.Elapsed.TotalSeconds);
                PrometheusMetrics.OperationLatency.WithLabels("lock").Observe(stopwatch.Elapsed.TotalSeconds);
                return Response.Ok();
            }
            catch
            {
                stopwatch.Stop();
                PrometheusMetrics.LockOperations.WithLabels("failed", "own-key").Inc();
                return Response.Fail();
            }
        })
        .WithoutWarmUp()
        .WithLoadSimulations(Simulation.KeepConstant(copies: 5, during: TimeSpan.FromMinutes(3)));

        var idempotencyScenario = Scenario.Create("mixed_idempotency", async context =>
        {
            PrometheusMetrics.IdempotencyOperations.WithLabels("started").Inc();
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            var operationId = $"payment:{context.ScenarioInfo.InstanceNumber}";

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                await coordinator.Idempotency.RunAsync(
                    operationId,
                    ttl: TimeSpan.FromMinutes(5),
                    action: async () => await Task.Delay(30)
                );
                stopwatch.Stop();
                PrometheusMetrics.IdempotencyOperations.WithLabels("success").Inc();
                PrometheusMetrics.IdempotencyLatency.Observe(stopwatch.Elapsed.TotalSeconds);
                PrometheusMetrics.OperationLatency.WithLabels("idempotency").Observe(stopwatch.Elapsed.TotalSeconds);
                return Response.Ok();
            }
            catch
            {
                stopwatch.Stop();
                PrometheusMetrics.IdempotencyOperations.WithLabels("failed").Inc();
                return Response.Fail();
            }
        })
        .WithoutWarmUp()
        .WithLoadSimulations(Simulation.KeepConstant(copies: 8, during: TimeSpan.FromMinutes(3)));

        var sagaScenario = Scenario.Create("mixed_saga", async context =>
        {
            PrometheusMetrics.SagaOperations.WithLabels("started").Inc();
            var coordinator = serviceProvider.GetRequiredService<ICoordinator>();
            var sagaId = $"order:{context.ScenarioInfo.InstanceNumber}";

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                await coordinator.Saga.RunAsync(sagaId, async saga =>
                {
                    await saga.Step("step1", async () => await Task.Delay(20));
                    await saga.Step("step2", async () => await Task.Delay(30));
                });
                stopwatch.Stop();
                PrometheusMetrics.SagaOperations.WithLabels("success").Inc();
                PrometheusMetrics.SagaLatency.Observe(stopwatch.Elapsed.TotalSeconds);
                PrometheusMetrics.OperationLatency.WithLabels("saga").Observe(stopwatch.Elapsed.TotalSeconds);
                return Response.Ok();
            }
            catch
            {
                stopwatch.Stop();
                PrometheusMetrics.SagaOperations.WithLabels("failed").Inc();
                return Response.Fail();
            }
        })
        .WithoutWarmUp()
        .WithLoadSimulations(Simulation.KeepConstant(copies: 3, during: TimeSpan.FromMinutes(3)));

        NBomberRunner
            .RegisterScenarios(lockScenario, idempotencyScenario, sagaScenario)
            .Run();

        Console.WriteLine("\n[Completed] Mixed workload test finished. Check HTML report.\n");
    }

    private static void RunAllTests()
    {
        Console.WriteLine("\n[Running] Lock, Idempotency, Saga and Mixed tests, one after another (about 10 minutes)...\n");

        RunLockTest();
        Thread.Sleep(2000);

        RunIdempotencyTest();
        Thread.Sleep(2000);

        RunSagaTest();
        Thread.Sleep(2000);

        RunMixedTest();

        Console.WriteLine("\n[Completed] All tests finished!\n");
    }

    private sealed class RedisFencingTokens(IDatabase database) : IFencingTokenProvider
    {
        public async Task<long> NextAsync(string key) =>
            (long)await database.StringIncrementAsync("fence:" + key);
    }

    private static ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();

        // Add Chd.Coordination with Redis
        services.AddCoordination(opt =>
        {
            opt.RedisConnectionString = "localhost:3334,abortConnect=false,connectTimeout=3000,syncTimeout=3000";
        });
        services.AddSingleton<IDatabase>(sp =>
            sp.GetRequiredService<IConnectionMultiplexer>().GetDatabase());
        services.AddSingleton<IFencingTokenProvider, RedisFencingTokens>();

        return services.BuildServiceProvider();
    }

    private static string? SelectScenario(string[] args)
    {
        if (args.Length > 0)
        {
            Console.WriteLine($"[Auto-selected] Scenario {args[0]}");
            Console.WriteLine();
            return args[0];
        }

        Console.WriteLine("Available scenarios:");
        Console.WriteLine("  1. Distributed Lock (Chd.Coordination)");
        Console.WriteLine("  2. Idempotency Performance Test");
        Console.WriteLine("  3. Saga Performance Test");
        Console.WriteLine("  4. Mixed Workload Test");
        Console.WriteLine("  5. Run ALL Lock, Idempotency, Saga and Mixed Tests");
        Console.WriteLine("  6. Mapping Comparison (CHD vs AutoMapper)");
        Console.WriteLine("  7. Logging Aspect Comparison (CHD vs Castle)");
        Console.WriteLine("  8. Mediator Comparison (CHD vs MediatR)");
        Console.WriteLine();
        Console.Write("Select scenario (1-8): ");
        return Console.ReadLine();
    }

    private static string DashboardFor(string choice) => choice switch
    {
        "1" => "chd-lock",
        "2" => "chd-idempotency",
        "3" => "chd-saga",
        "4" => "chd-mixed",
        "5" => "chd-all",
        "6" => "chd-mapping",
        "7" => "chd-logging",
        "8" => "chd-mediator",
        _ => "chd-all"
    };

    private static void CheckAndStartMonitoring(string dashboardUid)
    {
        Console.WriteLine("========================================");
        Console.WriteLine("   Monitoring Stack Check");
        Console.WriteLine("========================================");
        Console.WriteLine();

        // Check if Docker is running
        if (!MonitoringHelper.IsDockerRunning())
        {
            Console.WriteLine("❌ [REQUIRED] Docker Desktop is not running!");
            Console.WriteLine();
            Console.WriteLine("   📥 Please install and start Docker Desktop:");
            Console.WriteLine("   → Windows/Mac: https://www.docker.com/products/docker-desktop");
            Console.WriteLine("   → Linux: https://docs.docker.com/engine/install/");
            Console.WriteLine();
            Console.WriteLine("   ⚠️  Without Docker:");
            Console.WriteLine("   • Metrics will NOT be available");
            Console.WriteLine("   • Grafana dashboards will NOT work");
            Console.WriteLine("   • Only basic load tests will run");
            Console.WriteLine();

            Console.Write("Continue without monitoring? (y/n): ");
            var answer = Console.ReadLine();
            if (answer?.ToLower() != "y")
            {
                Console.WriteLine("Exiting... Please install Docker and try again.");
                Environment.Exit(0);
            }

            Console.WriteLine();
            Console.WriteLine("⚠️  [WARNING] Continuing without monitoring...");
            Console.WriteLine();
            return;
        }

        Console.WriteLine("✅ Docker Desktop is running");
        Console.WriteLine();

        // Check if monitoring stack is running
        if (MonitoringHelper.IsMonitoringStackRunning())
        {
            Console.WriteLine("✅ Monitoring stack is already running");
            Console.WriteLine();
            Console.WriteLine("📊 Metrics available at:");
            Console.WriteLine("   • Grafana:    http://localhost:3347 (admin / admin)");
            Console.WriteLine($"   • Dashboard:  {MonitoringHelper.DashboardUrl(dashboardUid)}");
            Console.WriteLine("   The lock test runs for 60 seconds. Grafana fills after the first scrape (~5s). Stay on that dashboard until the run finishes.");
            Console.WriteLine("   • Prometheus: http://localhost:3346");
            Console.WriteLine();
        }
        else
        {
            // Check if Docker images are downloaded
            var missingImages = MonitoringHelper.GetMissingImages();

            if (missingImages.Count > 0)
            {
                Console.WriteLine("📦 [FIRST-TIME SETUP] Missing Docker images detected:");
                foreach (var image in missingImages)
                {
                    Console.WriteLine($"   ❌ {image}");
                }
                Console.WriteLine();
                Console.WriteLine("   These will be downloaded automatically.");
                Console.WriteLine("   Estimated time: 2-5 minutes");
                Console.WriteLine("   ✨ This only happens ONCE - future runs are instant!");
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine("⚠️  Monitoring stack is not running");
                Console.WriteLine();
            }

            Console.WriteLine("Starting the monitoring stack so this test can be shown in Grafana.");
            Console.WriteLine();

            var solutionDir = MonitoringHelper.GetSolutionDirectory();
            Console.WriteLine($"   Solution directory: {solutionDir}");
            Console.WriteLine();

            bool success = missingImages.Count > 0
                ? MonitoringHelper.StartMonitoringStackWithProgress(solutionDir)
                : MonitoringHelper.StartMonitoringStack(solutionDir);

            if (success)
            {
                Console.WriteLine("✅ Monitoring stack started successfully!");
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine("❌ Could not start monitoring stack automatically");
                Console.WriteLine("   📖 Manual setup: run Executables\\start-monitoring.bat");
                Console.WriteLine();
            }
        }

        Console.WriteLine("========================================");
        Console.WriteLine();
    }
}
    
