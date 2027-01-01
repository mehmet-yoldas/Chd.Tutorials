using Chd.Coordination.Abstractions;
using Chd.Coordination.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Chd.UnitTest.Coordination;

public class SagaCompensationTests
{
    private const string Redis = "localhost:3334";

    private static ServiceProvider BuildProvider(ICoordinationMetrics? metrics = null)
    {
        var services = new ServiceCollection();
        services.AddCoordination(opt => opt.RedisConnectionString = Redis);
        if (metrics != null)
            services.AddSingleton(metrics);
        return services.BuildServiceProvider();
    }

    private static string NewSagaId() => $"test:saga:{Guid.NewGuid()}";

    private static Task<bool> StepDoneAsync(ServiceProvider provider, string sagaId, string step)
        => provider.GetRequiredService<IDatabase>().KeyExistsAsync($"saga:{sagaId}:step:{step}");

    [Fact]
    public async Task Failure_Compensates_Completed_Steps_In_Reverse_Order()
    {
        using var provider = BuildProvider();
        var saga = provider.GetRequiredService<ICoordinator>().Saga;
        var log = new List<string>();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => saga.RunAsync(NewSagaId(), async s =>
        {
            await s.Step("charge", () => Task.CompletedTask, () => { log.Add("refund"); return Task.CompletedTask; });
            await s.Step("reserve", () => Task.CompletedTask, () => { log.Add("release"); return Task.CompletedTask; });
            await s.Step("ship", () => throw new InvalidOperationException("ship failed"));
        }));

        Assert.Equal("ship failed", ex.Message);
        Assert.Equal(new[] { "release", "refund" }, log);
    }

    [Fact]
    public async Task Steps_Without_Compensation_Are_Not_Compensated()
    {
        using var provider = BuildProvider();
        var saga = provider.GetRequiredService<ICoordinator>().Saga;
        var sagaId = NewSagaId();
        var log = new List<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => saga.RunAsync(sagaId, async s =>
        {
            await s.Step("charge", () => Task.CompletedTask, () => { log.Add("refund"); return Task.CompletedTask; });
            await s.Step("notify", () => Task.CompletedTask);
            await s.Step("ship", () => throw new InvalidOperationException());
        }));

        Assert.Equal(new[] { "refund" }, log);
        Assert.True(await StepDoneAsync(provider, sagaId, "notify"));
        Assert.False(await StepDoneAsync(provider, sagaId, "charge"));
    }

    [Fact]
    public async Task Steps_Completed_In_Earlier_Run_Are_Compensated_After_Resume()
    {
        using var provider = BuildProvider();
        var saga = provider.GetRequiredService<ICoordinator>().Saga;
        var db = provider.GetRequiredService<IDatabase>();
        var sagaId = NewSagaId();
        var log = new List<string>();

        // Simulate a run that stopped after "charge" without compensating, e.g. a process crash.
        await db.StringSetAsync($"saga:{sagaId}:step:charge", "done", TimeSpan.FromDays(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => saga.RunAsync(sagaId, async s =>
        {
            await s.Step("charge", () => { log.Add("charge"); return Task.CompletedTask; }, () => { log.Add("refund"); return Task.CompletedTask; });
            await s.Step("reserve", () => { log.Add("reserve"); return Task.CompletedTask; }, () => { log.Add("release"); return Task.CompletedTask; });
            await s.Step("ship", () => throw new InvalidOperationException());
        }));

        Assert.Equal(new[] { "reserve", "release", "refund" }, log);
    }

    [Fact]
    public async Task Compensated_Steps_Run_Again_On_Retry()
    {
        using var provider = BuildProvider();
        var saga = provider.GetRequiredService<ICoordinator>().Saga;
        var sagaId = NewSagaId();
        var charges = 0;
        var fail = true;

        Func<ISagaBuilder, Task> build = async s =>
        {
            await s.Step("charge", () => { charges++; return Task.CompletedTask; }, () => Task.CompletedTask);
            await s.Step("ship", () => fail ? throw new InvalidOperationException() : Task.CompletedTask);
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => saga.RunAsync(sagaId, build));
        Assert.False(await StepDoneAsync(provider, sagaId, "charge"));

        fail = false;
        await saga.RunAsync(sagaId, build);

        Assert.Equal(2, charges);
        Assert.True(await StepDoneAsync(provider, sagaId, "charge"));
        Assert.True(await StepDoneAsync(provider, sagaId, "ship"));
    }

    [Fact]
    public async Task Compensation_Failure_Throws_AggregateException_And_Continues()
    {
        using var provider = BuildProvider();
        var saga = provider.GetRequiredService<ICoordinator>().Saga;
        var sagaId = NewSagaId();
        var refunded = false;

        var ex = await Assert.ThrowsAsync<AggregateException>(() => saga.RunAsync(sagaId, async s =>
        {
            await s.Step("charge", () => Task.CompletedTask, () => { refunded = true; return Task.CompletedTask; });
            await s.Step("reserve", () => Task.CompletedTask, () => throw new TimeoutException("release failed"));
            await s.Step("ship", () => throw new InvalidOperationException("ship failed"));
        }));

        Assert.True(refunded);
        Assert.Equal(2, ex.InnerExceptions.Count);
        Assert.IsType<InvalidOperationException>(ex.InnerExceptions[0]);
        Assert.IsType<TimeoutException>(ex.InnerExceptions[1]);
        Assert.True(await StepDoneAsync(provider, sagaId, "reserve"));
        Assert.False(await StepDoneAsync(provider, sagaId, "charge"));
    }

    [Fact]
    public async Task Compensation_Records_SagaCompensated_Metric()
    {
        var metrics = new CompensationMetrics();
        using var provider = BuildProvider(metrics);
        var saga = provider.GetRequiredService<ICoordinator>().Saga;

        await Assert.ThrowsAsync<InvalidOperationException>(() => saga.RunAsync(NewSagaId(), async s =>
        {
            await s.Step("charge", () => Task.CompletedTask, () => Task.CompletedTask);
            await s.Step("reserve", () => Task.CompletedTask, () => Task.CompletedTask);
            await s.Step("ship", () => throw new InvalidOperationException());
        }));

        Assert.Equal(new[] { "reserve", "charge" }, metrics.Compensated);
        Assert.Equal(1, metrics.Failed);
    }

    [Fact]
    public async Task Step_Without_Compensation_Keeps_Completed_Steps_On_Failure()
    {
        using var provider = BuildProvider();
        var saga = provider.GetRequiredService<ICoordinator>().Saga;
        var sagaId = NewSagaId();
        var charges = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => saga.RunAsync(sagaId, async s =>
        {
            await s.Step("charge", () => { charges++; return Task.CompletedTask; });
            await s.Step("ship", () => throw new InvalidOperationException());
        }));

        Assert.True(await StepDoneAsync(provider, sagaId, "charge"));

        await saga.RunAsync(sagaId, async s =>
        {
            await s.Step("charge", () => { charges++; return Task.CompletedTask; });
            await s.Step("ship", () => Task.CompletedTask);
        });

        Assert.Equal(1, charges);
    }

    private sealed class CompensationMetrics : ICoordinationMetrics
    {
        public List<string> Compensated { get; } = new();
        public int Failed;

        public void LockAcquired(string resource, TimeSpan elapsed) { }
        public void LockFailed(string resource) { }
        public void LockReleased(string resource) { }
        public void LockTimeout(string resource, TimeSpan elapsed) { }
        public void LockContention(string resource, int attemptCount) { }
        public void IdempotencyHit(string operationId) { }
        public void IdempotencyMiss(string operationId) { }
        public void IdempotencyExecuted(string operationId, TimeSpan elapsed) { }
        public void IdempotencyFailed(string operationId, string error) { }
        public void SagaStarted(string sagaId) { }
        public void SagaCompleted(string sagaId, TimeSpan elapsed) { }
        public void SagaFailed(string sagaId, string stepName, string error) => Failed++;
        public void SagaCompensated(string sagaId, string stepName) => Compensated.Add(stepName);
        public void SagaStepExecuted(string sagaId, string stepName, TimeSpan elapsed) { }
    }
}