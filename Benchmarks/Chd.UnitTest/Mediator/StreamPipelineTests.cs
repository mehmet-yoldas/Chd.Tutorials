using System.Runtime.CompilerServices;
using Chd.Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Chd.UnitTest.Mediator;

public class StreamTrace
{
    public List<string> Entries { get; } = new();
}

public interface ITracedStream { }

public record StreamNumbers(int Count) : IStreamRequest<int>, ITracedStream;

public class StreamNumbersHandler : IStreamRequestHandler<StreamNumbers, int>
{
    private readonly StreamTrace _trace;
    public StreamNumbersHandler(StreamTrace trace) => _trace = trace;

    public async IAsyncEnumerable<int> Handle(StreamNumbers request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _trace.Entries.Add("handler");
        for (var i = 1; i <= request.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return i;
        }
    }
}

public record StreamWords : IStreamRequest<string>;

public class StreamWordsHandler : IStreamRequestHandler<StreamWords, string>
{
    public async IAsyncEnumerable<string> Handle(StreamWords request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Yield();
        yield return "one";
        yield return "two";
    }
}

public class OuterStreamBehavior<TRequest, TResponse> : IStreamPipelineBehavior<TRequest, TResponse>
    where TRequest : ITracedStream
{
    private readonly StreamTrace _trace;
    public OuterStreamBehavior(StreamTrace trace) => _trace = trace;

    public async IAsyncEnumerable<TResponse> Handle(TRequest request, StreamHandlerDelegate<TResponse> next, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _trace.Entries.Add("outer before");
        await foreach (var item in next().WithCancellation(cancellationToken))
            yield return item;
        _trace.Entries.Add("outer after");
    }
}

public class OddNumbersStreamBehavior : IStreamPipelineBehavior<StreamNumbers, int>
{
    private readonly StreamTrace _trace;
    public OddNumbersStreamBehavior(StreamTrace trace) => _trace = trace;

    public async IAsyncEnumerable<int> Handle(StreamNumbers request, StreamHandlerDelegate<int> next, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _trace.Entries.Add("inner before");
        await foreach (var item in next().WithCancellation(cancellationToken))
        {
            if (item % 2 == 1)
                yield return item * 10;
        }
        _trace.Entries.Add("inner after");
    }
}

public class StreamPipelineTests
{
    private static ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddScoped<StreamTrace>();
        services.AddChdMediator();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task CreateStream_Should_Run_Closed_And_Open_Generic_Behaviors_In_Order()
    {
        using var sp = Build();
        using var scope = sp.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var items = new List<int>();
        await foreach (var item in sender.CreateStream(new StreamNumbers(3)))
            items.Add(item);

        Assert.Equal(new[] { 10, 30 }, items);
        Assert.Equal(
            new[] { "outer before", "inner before", "handler", "inner after", "outer after" },
            scope.ServiceProvider.GetRequiredService<StreamTrace>().Entries);
    }

    [Fact]
    public async Task CreateStream_Should_Skip_Open_Generic_Behavior_When_Constraint_Is_Not_Met()
    {
        using var sp = Build();
        using var scope = sp.CreateScope();

        var items = new List<string>();
        await foreach (var item in scope.ServiceProvider.GetRequiredService<IMediator>().CreateStream(new StreamWords()))
            items.Add(item);

        Assert.Equal(new[] { "one", "two" }, items);
        Assert.Empty(scope.ServiceProvider.GetRequiredService<StreamTrace>().Entries);
    }

    [Fact]
    public async Task CreateStream_Object_Should_Dispatch_By_Runtime_Type_And_Run_Behaviors()
    {
        using var sp = Build();
        using var scope = sp.CreateScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var numbers = new List<object?>();
        await foreach (var item in sender.CreateStream((object)new StreamNumbers(3)))
            numbers.Add(item);

        var words = new List<object?>();
        await foreach (var item in sender.CreateStream((object)new StreamWords()))
            words.Add(item);

        Assert.Equal(new object?[] { 10, 30 }, numbers);
        Assert.Equal(new object?[] { "one", "two" }, words);
        Assert.Contains("outer before", scope.ServiceProvider.GetRequiredService<StreamTrace>().Entries);
    }

    [Fact]
    public async Task CreateStream_Object_Should_Throw_MissingHandlerException_For_Unknown_Request()
    {
        using var sp = Build();
        using var scope = sp.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<MissingHandlerException>(async () =>
        {
            await foreach (var _ in sender.CreateStream((object)new UnknownStream()))
            {
            }
        });

        await Assert.ThrowsAsync<MissingHandlerException>(async () =>
        {
            await foreach (var _ in sender.CreateStream((object)"not a stream request"))
            {
            }
        });
    }

    [Fact]
    public void CreateStream_Object_Should_Throw_NotSupportedException_For_Old_Style_IMediator()
    {
        IMediator mediator = new OldStyleMediator();

        Assert.Throws<NotSupportedException>(() => mediator.CreateStream((object)new StreamNumbers(1)));
    }

    [Fact]
    public async Task CreateStream_Object_Should_Pass_Cancellation_From_WithCancellation()
    {
        using var sp = Build();
        using var scope = sp.CreateScope();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in sender.CreateStream((object)new StreamNumbers(3)).WithCancellation(cts.Token))
            {
            }
        });
    }
}
