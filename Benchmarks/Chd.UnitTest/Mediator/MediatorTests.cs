using System.Collections.Concurrent;
using Chd.Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Chd.UnitTest.Mediator;

public static class Log
{
    public static ConcurrentQueue<string> Entries { get; } = new();
    public static List<string> Snapshot() => Entries.ToList();
    public static void Clear() => Entries.Clear();
}


public record Ping(string Text) : IRequest<string>;

public class PingHandler : IRequestHandler<Ping, string>
{
    public Task<string> Handle(Ping request, CancellationToken cancellationToken) => Task.FromResult("pong " + request.Text);
}

public record DeleteOrder(int Id) : IRequest;

public class DeleteOrderHandler : IRequestHandler<DeleteOrder>
{
    public Task Handle(DeleteOrder request, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("deleted " + request.Id);
        return Task.CompletedTask;
    }
}

public record OrderPlaced(int Id) : INotification;

public class OrderPlacedEmail : INotificationHandler<OrderPlaced>
{
    public Task Handle(OrderPlaced notification, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("email " + notification.Id);
        return Task.CompletedTask;
    }
}

public class OrderPlacedAudit : INotificationHandler<OrderPlaced>
{
    public Task Handle(OrderPlaced notification, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("audit " + notification.Id);
        return Task.CompletedTask;
    }
}

public record NobodyListens : INotification;

public record Unknown(int Id) : IRequest<int>;

public class TraceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("behavior before");
        var response = await next(cancellationToken);
        Log.Entries.Enqueue("behavior after");
        return response;
    }
}


public class PingPreProcessor : IRequestPreProcessor<Ping>
{
    public Task Process(Ping request, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("pre");
        return Task.CompletedTask;
    }
}

public class GlobalPreProcessor<TRequest> : IRequestPreProcessor<TRequest> where TRequest : notnull
{
    public Task Process(TRequest request, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("global pre");
        return Task.CompletedTask;
    }
}

public class PingPostProcessor : IRequestPostProcessor<Ping, string>
{
    public Task Process(Ping request, string response, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("post " + response);
        return Task.CompletedTask;
    }
}


public class OrderNotFoundException : Exception { }

public record Failing(bool Fail) : IRequest<string>;

public class FailingHandler : IRequestHandler<Failing, string>
{
    public Task<string> Handle(Failing request, CancellationToken cancellationToken)
        => request.Fail ? throw new OrderNotFoundException() : Task.FromResult("ok");
}

public class FailingExceptionAction : IRequestExceptionAction<Failing, Exception>
{
    public Task Execute(Failing request, Exception exception, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("action " + exception.GetType().Name);
        return Task.CompletedTask;
    }
}

public class FailingNotFoundHandler : IRequestExceptionHandler<Failing, string, OrderNotFoundException>
{
    public static bool HandleIt = true;

    public Task Handle(Failing request, OrderNotFoundException exception, RequestExceptionHandlerState<string> state, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("exception handler");
        if (HandleIt)
            state.SetHandled("fallback");
        return Task.CompletedTask;
    }
}

public class FailingGenericExceptionHandler : IRequestExceptionHandler<Failing, string, Exception>
{
    public Task Handle(Failing request, Exception exception, RequestExceptionHandlerState<string> state, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("base exception handler");
        return Task.CompletedTask;
    }
}


public record CountTo(int Count) : IStreamRequest<int>;

public class CountToHandler : IStreamRequestHandler<CountTo, int>
{
    public async IAsyncEnumerable<int> Handle(CountTo request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 1; i <= request.Count; i++)
        {
            await Task.Yield();
            yield return i;
        }
    }
}

public record UnknownStream : IStreamRequest<int>;


public record SlowEvent : INotification;

public class SlowEventA : INotificationHandler<SlowEvent>
{
    public static TaskCompletionSource? Gate;

    public async Task Handle(SlowEvent notification, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("A start");
        if (Gate != null)
            await Gate.Task;
        Log.Entries.Enqueue("A end");
    }
}

public class SlowEventB : INotificationHandler<SlowEvent>
{
    public Task Handle(SlowEvent notification, CancellationToken cancellationToken)
    {
        Log.Entries.Enqueue("B");
        SlowEventA.Gate?.TrySetResult();
        return Task.CompletedTask;
    }
}


public class OldStyleMediator : IMediator
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        => Task.FromResult(default(TResponse)!);

    public Task Send(IRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification => Task.CompletedTask;
}

public class MediatorTests
{
    private static ServiceProvider Build(Action<ChdMediatorOptions>? configure = null)
    {
        var services = new ServiceCollection();
        if (configure == null)
            services.AddChdMediator();
        else
            services.AddChdMediator(configure);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Send_Should_Return_Handler_Response()
    {
        // Arrange
        using var sp = Build();
        var mediator = sp.GetRequiredService<IMediator>();

        // Act
        var result = await mediator.Send(new Ping("x"));

        // Assert
        Assert.Equal("pong x", result);
    }

    [Fact]
    public async Task Send_Should_Run_Handler_For_Request_Without_Response()
    {
        Log.Clear();
        using var sp = Build();

        await sp.GetRequiredService<IMediator>().Send(new DeleteOrder(3));

        Assert.Contains("deleted 3", Log.Snapshot());
    }

    [Fact]
    public async Task Publish_Should_Run_Handlers_Sequentially_By_Default()
    {
        Log.Clear();
        using var sp = Build();

        await sp.GetRequiredService<IMediator>().Publish(new OrderPlaced(1));

        var entries = Log.Snapshot().Where(e => e.EndsWith(" 1")).ToList();
        Assert.Equal(new[] { "email 1", "audit 1" }, entries);
    }

    [Fact]
    public async Task Publish_Should_Complete_When_Notification_Has_No_Handler()
    {
        using var sp = Build();

        await sp.GetRequiredService<IMediator>().Publish(new NobodyListens());
    }

    [Fact]
    public async Task Send_Should_Throw_MissingHandlerException_For_Unknown_Request()
    {
        using var sp = Build();

        await Assert.ThrowsAsync<MissingHandlerException>(() => sp.GetRequiredService<IMediator>().Send(new Unknown(1)));
    }

    [Fact]
    public void AddChdMediator_Should_Accept_Lifetime()
    {
        var services = new ServiceCollection();
        services.AddChdMediator(ServiceLifetime.Transient);
        using var sp = services.BuildServiceProvider();

        Assert.NotSame(sp.GetRequiredService<IMediator>(), sp.GetRequiredService<IMediator>());
    }

    [Fact]
    public void Sender_And_Publisher_Should_Resolve_To_Mediator_Instance()
    {
        var services = new ServiceCollection();
        services.AddChdMediator(ServiceLifetime.Scoped);
        using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();

        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        Assert.Same(mediator, scope.ServiceProvider.GetRequiredService<ISender>());
        Assert.Same(mediator, scope.ServiceProvider.GetRequiredService<IPublisher>());
    }

    [Fact]
    public async Task Old_Style_IMediator_Implementation_Should_Still_Compile()
    {
        IMediator mediator = new OldStyleMediator();

        await mediator.Send(new Ping("x"));
        await mediator.Publish(new OrderPlaced(1));

        await Assert.ThrowsAsync<NotSupportedException>(() => mediator.Send((object)new Ping("x")));
        await Assert.ThrowsAsync<NotSupportedException>(() => mediator.Publish((object)new OrderPlaced(1)));
        Assert.Throws<NotSupportedException>(() => mediator.CreateStream(new CountTo(1)));
    }

    [Fact]
    public async Task PreProcessors_Should_Run_Before_Behaviors_And_PostProcessors_After()
    {
        Log.Clear();
        using var sp = Build();

        var result = await sp.GetRequiredService<ISender>().Send(new Ping("p"));

        Assert.Equal("pong p", result);
        var entries = Log.Snapshot();
        var pre = entries.IndexOf("pre");
        var globalPre = entries.IndexOf("global pre");
        var before = entries.IndexOf("behavior before");
        var after = entries.IndexOf("behavior after");
        var post = entries.IndexOf("post pong p");
        Assert.True(pre >= 0 && globalPre >= 0 && before >= 0 && after >= 0 && post >= 0, string.Join(",", entries));
        Assert.True(pre < before && globalPre < before);
        Assert.True(after < post);
    }

    [Fact]
    public async Task ExceptionHandler_Should_Return_Response_When_Handled()
    {
        Log.Clear();
        FailingNotFoundHandler.HandleIt = true;
        using var sp = Build();

        var result = await sp.GetRequiredService<IMediator>().Send(new Failing(true));

        Assert.Equal("fallback", result);
        var entries = Log.Snapshot();
        Assert.Contains("action OrderNotFoundException", entries);
        Assert.Contains("exception handler", entries);
        Assert.DoesNotContain("base exception handler", entries);
    }

    [Fact]
    public async Task Exception_Should_Be_Rethrown_When_Not_Handled()
    {
        Log.Clear();
        FailingNotFoundHandler.HandleIt = false;
        try
        {
            using var sp = Build();

            await Assert.ThrowsAsync<OrderNotFoundException>(() => sp.GetRequiredService<IMediator>().Send(new Failing(true)));

            var entries = Log.Snapshot();
            Assert.Contains("action OrderNotFoundException", entries);
            Assert.Contains("base exception handler", entries);
        }
        finally
        {
            FailingNotFoundHandler.HandleIt = true;
        }
    }

    [Fact]
    public async Task ExceptionHandlers_Should_Not_Run_When_There_Is_No_Exception()
    {
        Log.Clear();
        using var sp = Build();

        Assert.Equal("ok", await sp.GetRequiredService<IMediator>().Send(new Failing(false)));
        Assert.DoesNotContain("exception handler", Log.Snapshot());
    }

    [Fact]
    public async Task CreateStream_Should_Yield_Items()
    {
        using var sp = Build();
        var items = new List<int>();

        await foreach (var item in sp.GetRequiredService<ISender>().CreateStream(new CountTo(3)))
            items.Add(item);

        Assert.Equal(new[] { 1, 2, 3 }, items);
    }

    [Fact]
    public async Task CreateStream_Should_Throw_MissingHandlerException_For_Unknown_Request()
    {
        using var sp = Build();

        await Assert.ThrowsAsync<MissingHandlerException>(async () =>
        {
            await foreach (var _ in sp.GetRequiredService<IMediator>().CreateStream(new UnknownStream()))
            {
            }
        });
    }

    [Fact]
    public async Task Send_Object_Should_Dispatch_By_Runtime_Type()
    {
        using var sp = Build();
        var mediator = sp.GetRequiredService<IMediator>();

        Assert.Equal("pong o", await mediator.Send((object)new Ping("o")));
        Assert.Equal(Unit.Value, await mediator.Send((object)new DeleteOrder(9)));
        await Assert.ThrowsAsync<MissingHandlerException>(() => mediator.Send((object)"not a request"));
    }

    [Fact]
    public async Task Publish_Object_Should_Dispatch_By_Runtime_Type()
    {
        Log.Clear();
        using var sp = Build();
        var mediator = sp.GetRequiredService<IMediator>();

        await mediator.Publish((object)new OrderPlaced(2));
        Assert.Contains("email 2", Log.Snapshot());

        await mediator.Publish((object)new NobodyListens());
        await Assert.ThrowsAsync<MissingHandlerException>(() => mediator.Publish((object)"not a notification"));
    }

    [Fact]
    public async Task Parallel_Publish_Should_Start_All_Handlers()
    {
        Log.Clear();
        SlowEventA.Gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            using var sp = Build(o => o.NotificationPublishStrategy = NotificationPublishStrategy.Parallel);

            var publish = sp.GetRequiredService<IPublisher>().Publish(new SlowEvent());
            var finished = await Task.WhenAny(publish, Task.Delay(TimeSpan.FromSeconds(10)));

            Assert.Same(publish, finished);
            await publish;
            Assert.Contains("B", Log.Snapshot());
        }
        finally
        {
            SlowEventA.Gate = null;
        }
    }

    [Fact]
    public async Task Options_Overload_Should_Keep_Sequential_Default()
    {
        Log.Clear();
        using var sp = Build(o => o.Lifetime = ServiceLifetime.Singleton);

        await sp.GetRequiredService<IMediator>().Publish(new OrderPlaced(4));

        var entries = Log.Snapshot().Where(e => e.EndsWith(" 4")).ToList();
        Assert.Equal(new[] { "email 4", "audit 4" }, entries);
    }
}