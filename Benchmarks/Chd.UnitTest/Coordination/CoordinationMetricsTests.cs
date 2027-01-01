using Chd.Coordination.Abstractions;
using Chd.Coordination.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace Chd.UnitTest.Coordination;

public class CoordinationMetricsTests
{
    private const string Redis = "localhost:3334";

    private static ServiceProvider BuildProvider(CountingMetrics metrics)
    {
        var services = new ServiceCollection();
        services.AddCoordination(opt => opt.RedisConnectionString = Redis);
        services.AddSingleton<ICoordinationMetrics>(metrics);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Lock_Records_Acquired_And_Released()
    {
        var metrics = new CountingMetrics();
        using var provider = BuildProvider(metrics);
        var coordinator = provider.GetRequiredService<ICoordinator>();

        await coordinator.Lock.RunAsync($"test:metrics:lock:{Guid.NewGuid()}", TimeSpan.FromSeconds(5), _ => Task.CompletedTask);

        Assert.Equal(1, metrics.LockAcquiredCount);
        Assert.Equal(1, metrics.LockReleasedCount);
    }

    [Fact]
    public async Task Lock_Records_Timeout_When_Held_By_Another_Caller()
    {
        var metrics = new CountingMetrics();
        using var provider = BuildProvider(metrics);
        var coordinator = provider.GetRequiredService<ICoordinator>();
        var key = $"test:metrics:lock:{Guid.NewGuid()}";

        var handle = await coordinator.Lock.AcquireAsync(key, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(1), CancellationToken.None);
        Assert.NotNull(handle);

        var second = await coordinator.Lock.AcquireAsync(key, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(200), CancellationToken.None);
        Assert.Null(second);
        await handle!.ReleaseAsync();

        Assert.Equal(1, metrics.LockTimeoutCount);
        Assert.Equal(1, metrics.LockReleasedCount);
    }

    [Fact]
    public async Task Idempotency_Records_Miss_Executed_And_Hit()
    {
        var metrics = new CountingMetrics();
        using var provider = BuildProvider(metrics);
        var coordinator = provider.GetRequiredService<ICoordinator>();
        var key = $"test:metrics:idem:{Guid.NewGuid()}";
        var runs = 0;

        await coordinator.Idempotency.RunAsync(key, TimeSpan.FromMinutes(1), () => { runs++; return Task.CompletedTask; });
        await coordinator.Idempotency.RunAsync(key, TimeSpan.FromMinutes(1), () => { runs++; return Task.CompletedTask; });

        Assert.Equal(1, runs);
        Assert.Equal(1, metrics.IdempotencyMissCount);
        Assert.Equal(1, metrics.IdempotencyExecutedCount);
        Assert.Equal(1, metrics.IdempotencyHitCount);
    }

    [Fact]
    public async Task Idempotency_Records_Failed_When_Action_Throws()
    {
        var metrics = new CountingMetrics();
        using var provider = BuildProvider(metrics);
        var coordinator = provider.GetRequiredService<ICoordinator>();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            coordinator.Idempotency.RunAsync($"test:metrics:idem:{Guid.NewGuid()}", TimeSpan.FromMinutes(1), () => throw new InvalidOperationException("failed")));

        Assert.Equal(1, metrics.IdempotencyFailedCount);
        Assert.Equal(0, metrics.IdempotencyExecutedCount);
    }

    [Fact]
    public async Task Saga_Records_Start_Steps_And_Completion()
    {
        var metrics = new CountingMetrics();
        using var provider = BuildProvider(metrics);
        var coordinator = provider.GetRequiredService<ICoordinator>();

        await coordinator.Saga.RunAsync($"test:metrics:saga:{Guid.NewGuid()}", async saga =>
        {
            await saga.Step("one", () => Task.CompletedTask);
            await saga.Step("two", () => Task.CompletedTask);
        });

        Assert.Equal(1, metrics.SagaStartedCount);
        Assert.Equal(2, metrics.SagaStepCount);
        Assert.Equal(1, metrics.SagaCompletedCount);
        Assert.Equal(0, metrics.SagaFailedCount);
    }

    [Fact]
    public async Task Saga_Records_Failed_Step_When_Step_Throws()
    {
        var metrics = new CountingMetrics();
        using var provider = BuildProvider(metrics);
        var coordinator = provider.GetRequiredService<ICoordinator>();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            coordinator.Saga.RunAsync($"test:metrics:saga:{Guid.NewGuid()}", async saga =>
            {
                await saga.Step("one", () => Task.CompletedTask);
                await saga.Step("two", () => throw new InvalidOperationException("failed"));
            }));

        Assert.Equal(1, metrics.SagaFailedCount);
        Assert.Equal("two", metrics.LastFailedStep);
        Assert.Equal(0, metrics.SagaCompletedCount);
    }

    private sealed class CountingMetrics : ICoordinationMetrics
    {
        public int LockAcquiredCount;
        public int LockReleasedCount;
        public int LockTimeoutCount;
        public int IdempotencyHitCount;
        public int IdempotencyMissCount;
        public int IdempotencyExecutedCount;
        public int IdempotencyFailedCount;
        public int SagaStartedCount;
        public int SagaCompletedCount;
        public int SagaFailedCount;
        public int SagaStepCount;
        public string? LastFailedStep;

        public void LockAcquired(string resource, TimeSpan elapsed) => LockAcquiredCount++;
        public void LockFailed(string resource) { }
        public void LockReleased(string resource) => LockReleasedCount++;
        public void LockTimeout(string resource, TimeSpan elapsed) => LockTimeoutCount++;
        public void LockContention(string resource, int attemptCount) { }
        public void IdempotencyHit(string operationId) => IdempotencyHitCount++;
        public void IdempotencyMiss(string operationId) => IdempotencyMissCount++;
        public void IdempotencyExecuted(string operationId, TimeSpan elapsed) => IdempotencyExecutedCount++;
        public void IdempotencyFailed(string operationId, string error) => IdempotencyFailedCount++;
        public void SagaStarted(string sagaId) => SagaStartedCount++;
        public void SagaCompleted(string sagaId, TimeSpan elapsed) => SagaCompletedCount++;
        public void SagaFailed(string sagaId, string stepName, string error) { SagaFailedCount++; LastFailedStep = stepName; }
        public void SagaCompensated(string sagaId, string stepName) { }
        public void SagaStepExecuted(string sagaId, string stepName, TimeSpan elapsed) => SagaStepCount++;
    }
}
