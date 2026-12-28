using System.Diagnostics;
using ChdRoslynMediator.Demo.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace ChdRoslynMediator.Demo.Benchmarks;

public record BenchmarkResult(string Name, double NanosecondsPerCall, double BytesPerCall);

public static class DispatchBenchmark
{
    private const int Warmup = 10_000;
    private const int Iterations = 100_000;
    private const int Rounds = 5;

    public static async Task<List<BenchmarkResult>> RunAsync()
    {
        DemoOutput.Enabled = false;

        var chdServices = new ServiceCollection();
        chdServices.AddChdMediator();
        using var chdProvider = chdServices.BuildServiceProvider();

        var mediatRServices = new ServiceCollection();
        mediatRServices.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<MediatRPing>());
        using var mediatRProvider = mediatRServices.BuildServiceProvider();

        var chd = chdProvider.GetRequiredService<Chd.Mediator.IMediator>();
        var mediatR = mediatRProvider.GetRequiredService<MediatR.IMediator>();

        var chdPing = new ChdPing(41);
        var mediatRPing = new MediatRPing(41);

        // Make sure both return the same answer before measuring.
        var a = await chd.Send(chdPing);
        var b = await mediatR.Send(mediatRPing);
        if (a != b)
            throw new InvalidOperationException("Benchmark handlers returned different results.");

        var chdTimes = new List<double>();
        var chdBytes = new List<double>();
        var mediatRTimes = new List<double>();
        var mediatRBytes = new List<double>();

        for (var round = 0; round < Rounds; round++)
        {
            // Alternate the order so neither side always runs first.
            if (round % 2 == 0)
            {
                await Measure(() => chd.Send(chdPing), chdTimes, chdBytes);
                await Measure(() => mediatR.Send(mediatRPing), mediatRTimes, mediatRBytes);
            }
            else
            {
                await Measure(() => mediatR.Send(mediatRPing), mediatRTimes, mediatRBytes);
                await Measure(() => chd.Send(chdPing), chdTimes, chdBytes);
            }
        }

        DemoOutput.Enabled = true;

        return
        [
            new BenchmarkResult("Chd.Mediator.Roslyn", Median(chdTimes), Median(chdBytes)),
            new BenchmarkResult("MediatR 12.4.1", Median(mediatRTimes), Median(mediatRBytes)),
        ];
    }

    private static async Task Measure(Func<Task<int>> send, List<double> times, List<double> bytes)
    {
        for (var i = 0; i < Warmup; i++)
            await send();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();

        for (var i = 0; i < Iterations; i++)
            await send();

        var elapsed = Stopwatch.GetElapsedTime(start);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        times.Add(elapsed.TotalNanoseconds / Iterations);
        bytes.Add((double)allocated / Iterations);
    }

    private static double Median(List<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        return sorted[sorted.Count / 2];
    }
}
