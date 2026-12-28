using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using NBomber.CSharp;

namespace Chd.LoadTests;

// The same request, notification and handlers written once for each library.
public sealed record ChdPing(int Value) : Chd.Mediator.IRequest<int>;

public sealed class ChdPingHandler : Chd.Mediator.IRequestHandler<ChdPing, int>
{
    public Task<int> Handle(ChdPing request, CancellationToken cancellationToken)
        => Task.FromResult(request.Value + 1);
}

public sealed record ChdNotice(int Value) : Chd.Mediator.INotification;

public sealed class ChdNoticeCounter
{
    public int Count;
}

public sealed class ChdNoticeHandler : Chd.Mediator.INotificationHandler<ChdNotice>
{
    private readonly ChdNoticeCounter _counter;

    public ChdNoticeHandler(ChdNoticeCounter counter) => _counter = counter;

    public Task Handle(ChdNotice notification, CancellationToken cancellationToken)
    {
        _counter.Count++;
        return Task.CompletedTask;
    }
}

public sealed record MediatRPing(int Value) : MediatR.IRequest<int>;

public sealed class MediatRPingHandler : MediatR.IRequestHandler<MediatRPing, int>
{
    public Task<int> Handle(MediatRPing request, CancellationToken cancellationToken)
        => Task.FromResult(request.Value + 1);
}

public sealed record MediatRNotice(int Value) : MediatR.INotification;

public sealed class MediatRNoticeCounter
{
    public int Count;
}

public sealed class MediatRNoticeHandler : MediatR.INotificationHandler<MediatRNotice>
{
    private readonly MediatRNoticeCounter _counter;

    public MediatRNoticeHandler(MediatRNoticeCounter counter) => _counter = counter;

    public Task Handle(MediatRNotice notification, CancellationToken cancellationToken)
    {
        _counter.Count++;
        return Task.CompletedTask;
    }
}

public static class MediatorComparisonTest
{
    private const int BatchSize = 1000;

    public static void Run()
    {
        Console.WriteLine("\n[Running] Mediator comparison (CHD vs MediatR)...\n");
        Console.WriteLine("   Same request and notification, sent with two libraries. No pipeline behaviors.");
        Console.WriteLine("   • CHD: Chd.Mediator.Roslyn, handlers found at compile time");
        Console.WriteLine("   • MediatR: MediatR 12.4.1, handlers found with reflection");
        Console.WriteLine($"   Batch size: {BatchSize} calls");
        Console.WriteLine("   Grafana:    http://localhost:3347/d/chd-mediator (admin / admin)");
        Console.WriteLine();

        var chdServices = new ServiceCollection();
        chdServices.AddSingleton<ChdNoticeCounter>();
        chdServices.AddChdMediator();
        using var chdProvider = chdServices.BuildServiceProvider();

        var mediatRServices = new ServiceCollection();
        mediatRServices.AddSingleton<MediatRNoticeCounter>();
        mediatRServices.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<MediatRPing>());
        using var mediatRProvider = mediatRServices.BuildServiceProvider();

        var chd = chdProvider.GetRequiredService<Chd.Mediator.IMediator>();
        var mediatR = mediatRProvider.GetRequiredService<MediatR.IMediator>();
        var chdCounter = chdProvider.GetRequiredService<ChdNoticeCounter>();
        var mediatRCounter = mediatRProvider.GetRequiredService<MediatRNoticeCounter>();

        var chdPing = new ChdPing(41);
        var mediatRPing = new MediatRPing(41);
        var chdNotice = new ChdNotice(1);
        var mediatRNotice = new MediatRNotice(1);

        // Warm both mediators and check that they give the same answer and reach the notification handler.
        var chdAnswer = chd.Send(chdPing).GetAwaiter().GetResult();
        var mediatRAnswer = mediatR.Send(mediatRPing).GetAwaiter().GetResult();
        if (chdAnswer != mediatRAnswer)
            throw new InvalidOperationException("The mediator implementations returned different results.");

        chd.Publish(chdNotice).GetAwaiter().GetResult();
        mediatR.Publish(mediatRNotice).GetAwaiter().GetResult();
        if (chdCounter.Count != 1 || mediatRCounter.Count != 1)
            throw new InvalidOperationException("A notification did not reach its handler.");

        var scenario = Scenario.Create("mediator_comparison", async context =>
        {
            var failed = false;

            if (!await Measure("chd", "send", () => chd.Send(chdPing)))
                failed = true;

            if (!await Measure("mediatr", "send", () => mediatR.Send(mediatRPing)))
                failed = true;

            if (!await Measure("chd", "publish", () => chd.Publish(chdNotice)))
                failed = true;

            if (!await Measure("mediatr", "publish", () => mediatR.Publish(mediatRNotice)))
                failed = true;

            return failed ? Response.Fail() : Response.Ok();
        })
        .WithoutWarmUp()
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: 1, during: TimeSpan.FromSeconds(20)),
            Simulation.KeepConstant(copies: 2, during: TimeSpan.FromSeconds(20)),
            Simulation.KeepConstant(copies: 4, during: TimeSpan.FromSeconds(20))
        );

        NBomberRunner
            .RegisterScenarios(scenario)
            .Run();

        Console.WriteLine("\n[Completed] Mediator comparison finished.");
        Console.WriteLine("   Dashboard: http://localhost:3347/d/chd-mediator (admin / admin)\n");
    }

    private static async Task<bool> Measure(string library, string operation, Func<Task> call)
    {
        try
        {
            var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            var stopwatch = Stopwatch.StartNew();

            for (var i = 0; i < BatchSize; i++)
                await call();

            stopwatch.Stop();
            var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

            var elapsed = stopwatch.Elapsed.TotalSeconds;
            PrometheusMetrics.MediatorCalls.WithLabels(library, operation, "success").Inc(BatchSize);
            PrometheusMetrics.MediatorCallLatency.WithLabels(library, operation).Observe(elapsed / BatchSize);
            PrometheusMetrics.MediatorBatchLatency.WithLabels(library, operation).Observe(elapsed);
            PrometheusMetrics.MediatorAllocatedBytes.WithLabels(library, operation).Set((double)allocated / BatchSize);
            return true;
        }
        catch (Exception ex)
        {
            PrometheusMetrics.MediatorCalls.WithLabels(library, operation, "failed").Inc();
            Console.WriteLine($"Mediator failed ({library} {operation}): {ex.Message}");
            return false;
        }
    }
}
