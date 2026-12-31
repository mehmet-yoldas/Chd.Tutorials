#if NET10_0_OR_GREATER
using System.Reflection;
using Chd.Services.HostedServices;
using Cronos;

namespace Chd.UnitTest.Services;

public class CronJobServiceTests
{
    private sealed class TestCronJob : CronJobService
    {
        private int _runs;
        public int Runs => Volatile.Read(ref _runs);
        public bool FailFirst { get; init; }
        public TaskCompletionSource<bool> SecondRun { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TestCronJob(string expression, CronFormat format = CronFormat.Standard)
            : base(expression, TimeZoneInfo.Utc, format) { }

        public override void Run(CancellationToken cancellationToken)
        {
            var count = Interlocked.Increment(ref _runs);
            if (FailFirst && count == 1)
                throw new InvalidOperationException("first run failed");
            if (count >= 2)
                SecondRun.TrySetResult(true);
        }

        public override Task DoWork(CancellationToken cancellationToken)
        {
            Run(cancellationToken);
            return Task.CompletedTask;
        }

        public Task SchedulingTask =>
            (Task)typeof(CronJobService).GetField("_schedulingTask", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(this)!;
    }

    [Fact]
    public async Task EverySecondJob_RunsRepeatedly_AndStops()
    {
        using var job = new TestCronJob("* * * * * *", CronFormat.IncludeSeconds);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await job.StartAsync(CancellationToken.None);
        await job.SecondRun.Task.WaitAsync(timeout.Token);
        await job.StopAsync(timeout.Token);

        Assert.True(job.SchedulingTask.IsCompleted);
        var runs = job.Runs;
        await Task.Delay(1200);
        Assert.Equal(runs, job.Runs);
    }

    [Fact]
    public async Task FailingJob_IsScheduledAgain()
    {
        using var job = new TestCronJob("* * * * * *", CronFormat.IncludeSeconds) { FailFirst = true };

        await job.StartAsync(CancellationToken.None);
        await job.SecondRun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(job.SchedulingTask.IsFaulted);
        Assert.True(job.Runs >= 2);
        await job.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ScheduleLongerThanTimerLimit_StartsAndStopsCleanly()
    {
        using var job = new TestCronJob("0 0 1 1 *");
        await job.StartAsync(CancellationToken.None);
        await Task.Delay(50);
        Assert.False(job.SchedulingTask.IsCompleted);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await job.StopAsync(timeout.Token);

        Assert.True(job.SchedulingTask.IsCompleted);
        Assert.False(job.SchedulingTask.IsFaulted);
        Assert.Equal(0, job.Runs);
    }

    [Fact]
    public async Task LongDelay_CanBeCancelled()
    {
        var method = typeof(CronJobService).GetMethod("DelayChunkedAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        using var cts = new CancellationTokenSource();

        var delay = (Task)method.Invoke(null, new object[] { TimeSpan.FromDays(60), cts.Token })!;
        await Task.Delay(50);
        Assert.False(delay.IsCompleted);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => delay);
    }

    [Fact]
    public void InvalidCronExpression_Throws()
    {
        Assert.Throws<CronFormatException>(() => new TestCronJob("not a cron"));
    }
}
#endif
