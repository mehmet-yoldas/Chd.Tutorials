# Chd.Mediator.Roslyn Reference

Detailed reference for [Chd.Mediator.Roslyn](https://www.nuget.org/packages/Chd.Mediator.Roslyn/). The package README covers installation and the main usage.

[![NuGet](https://img.shields.io/nuget/v/Chd.Mediator.Roslyn.svg)](https://www.nuget.org/packages/Chd.Mediator.Roslyn/)
[![Downloads](https://img.shields.io/nuget/dt/Chd.Mediator.Roslyn.svg)](https://www.nuget.org/packages/Chd.Mediator.Roslyn/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Native AOT](https://img.shields.io/badge/Native%20AOT-compatible-brightgreen.svg)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)

## Table of Contents

- [About](#about)
- [Installation](#installation)
- [Usage](#usage)
- [Requests Without a Response](#requests-without-a-response)
- [Notifications](#notifications)
- [Pipeline Behaviors](#pipeline-behaviors)
- [Pre and Post Processors](#pre-and-post-processors)
- [Exception Handlers](#exception-handlers)
- [Streams](#streams)
- [ISender and IPublisher](#isender-and-ipublisher)
- [Parallel Notifications](#parallel-notifications)
- [Moving from MediatR](#moving-from-mediatr)
- [Authors](#authors)
- [Acknowledgements](#acknowledgements)

## 🧐 About

Chd.Mediator.Roslyn is a mediator for .NET. `Send` passes a request to its handler, and `Publish` passes a notification to every handler registered for it.
A source generator finds the handlers and behaviors when the project builds. It does not use reflection, which means it also works with Native AOT.

## 📦 Installation

Install the package with the .NET CLI.

```
dotnet add package Chd.Mediator.Roslyn --version 10.1.0
```

The package supports .NET 8 and .NET 10.

## Usage

Add the mediator to your services in Program.cs. `AddChdMediator` registers `IMediator`, `ISender` and `IPublisher`, along with the handlers, behaviors and processors in the current project and the projects it references.

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddChdMediator();
```

Everything is registered as scoped. To use another lifetime:

```csharp
builder.Services.AddChdMediator(ServiceLifetime.Transient);
```

Here is a request and its handler:

```csharp
using Chd.Mediator;

public record GetOrderQuery(int Id) : IRequest<OrderDto>;

public class GetOrderQueryHandler : IRequestHandler<GetOrderQuery, OrderDto>
{
    private readonly AppDbContext _db;
    public GetOrderQueryHandler(AppDbContext db) => _db = db;

    public async Task<OrderDto> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await _db.Orders.FindAsync(new object[] { request.Id }, cancellationToken);
        return new OrderDto(order!.Id, order.Total);
    }
}
```

Inject `IMediator` wherever you need to send the request:

```csharp
[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    public OrdersController(IMediator mediator) => _mediator = mediator;

    [HttpGet("{id}")]
    public Task<OrderDto> Get(int id) => _mediator.Send(new GetOrderQuery(id));
}
```

Each request needs exactly one handler. If the generator finds two, it reports error CHDM001 and the build fails. Sending a request that has no handler throws `MissingHandlerException`.

## Requests Without a Response

Use `IRequest` and `IRequestHandler<TRequest>` when the caller doesn't need a return value.

```csharp
public record DeleteOrderCommand(int Id) : IRequest;

public class DeleteOrderCommandHandler : IRequestHandler<DeleteOrderCommand>
{
    public Task Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
    {
        // delete the order
        return Task.CompletedTask;
    }
}

await mediator.Send(new DeleteOrderCommand(5));
```

## Notifications

A notification can have several handlers, or none. By default they run one after another.

```csharp
public record OrderPlaced(int OrderId) : INotification;

public class SendEmailHandler : INotificationHandler<OrderPlaced>
{
    public Task Handle(OrderPlaced notification, CancellationToken cancellationToken)
    {
        // send email
        return Task.CompletedTask;
    }
}

public class WriteAuditHandler : INotificationHandler<OrderPlaced>
{
    public Task Handle(OrderPlaced notification, CancellationToken cancellationToken)
    {
        // write audit log
        return Task.CompletedTask;
    }
}

await mediator.Publish(new OrderPlaced(5));
```

## Pipeline Behaviors

Pipeline behaviors wrap the handler. You can use them for logging, validation or timing. Call `next` to continue to the next behavior or to the handler.
An open generic behavior applies to all requests. A behavior with fixed types applies only to that request.
The generator orders behaviors by file name, then by their position in the file.

```csharp
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;
    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger) => _logger = logger;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Handling {Request}", typeof(TRequest).Name);
        var response = await next(cancellationToken);
        _logger.LogInformation("Handled {Request}", typeof(TRequest).Name);
        return response;
    }
}
```

## Pre and Post Processors

Pre processors run before the pipeline. Post processors run after the pipeline returns a response. If the handler throws and the exception isn't handled, post processors don't run.
Both can be open generic to apply to every request.

```csharp
public class LogPreProcessor : IRequestPreProcessor<GetOrderQuery>
{
    public Task Process(GetOrderQuery request, CancellationToken cancellationToken)
    {
        // runs before the handler
        return Task.CompletedTask;
    }
}

public class LogPostProcessor : IRequestPostProcessor<GetOrderQuery, OrderDto>
{
    public Task Process(GetOrderQuery request, OrderDto response, CancellationToken cancellationToken)
    {
        // runs after the handler
        return Task.CompletedTask;
    }
}
```

## Exception Handlers

If a pipeline behavior or the handler throws, exception actions run first. An action can log the error, for example, but it can't swallow it.

```csharp
public class LogOrderException : IRequestExceptionAction<GetOrderQuery, Exception>
{
    private readonly ILogger<LogOrderException> _logger;
    public LogOrderException(ILogger<LogOrderException> logger) => _logger = logger;

    public Task Execute(GetOrderQuery request, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Could not get order {Id}", request.Id);
        return Task.CompletedTask;
    }
}
```

Then the exception handlers run, starting with the ones for the most specific exception type. Call `state.SetHandled(...)` to return a response instead of throwing. If none of them handles the exception, the original exception is rethrown.

```csharp
public class GetOrderExceptionHandler : IRequestExceptionHandler<GetOrderQuery, OrderDto, KeyNotFoundException>
{
    public Task Handle(GetOrderQuery request, KeyNotFoundException exception, RequestExceptionHandlerState<OrderDto> state, CancellationToken cancellationToken)
    {
        state.SetHandled(new OrderDto(request.Id, 0));
        return Task.CompletedTask;
    }
}
```

## Streams

Use `IStreamRequest<TResponse>` to return results one at a time as `IAsyncEnumerable<T>`.

```csharp
public record GetOrdersQuery : IStreamRequest<OrderDto>;

public class GetOrdersQueryHandler : IStreamRequestHandler<GetOrdersQuery, OrderDto>
{
    private readonly AppDbContext _db;
    public GetOrdersQueryHandler(AppDbContext db) => _db = db;

    public async IAsyncEnumerable<OrderDto> Handle(GetOrdersQuery request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var order in _db.Orders.AsAsyncEnumerable().WithCancellation(cancellationToken))
            yield return new OrderDto(order.Id, order.Total);
    }
}

await foreach (var order in mediator.CreateStream(new GetOrdersQuery()))
{
    // use order
}
```

Normal pipeline behaviors, processors and exception handlers don't apply to streams. For streams, implement `IStreamPipelineBehavior<TRequest, TResponse>`. It can be closed or open generic, and stream behaviors run in the same order as other behaviors.

```csharp
public class StreamLoggingBehavior<TRequest, TResponse> : IStreamPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async IAsyncEnumerable<TResponse> Handle(TRequest request, StreamHandlerDelegate<TResponse> next,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in next().WithCancellation(cancellationToken))
        {
            yield return item;
        }
    }
}
```

You can also pass a stream request as `object`:

```csharp
object request = new GetOrdersQuery();
await foreach (var item in mediator.CreateStream(request))
{
    // item is object?
}
```

## ISender and IPublisher

`ISender` has `Send` and `CreateStream`. `IPublisher` has `Publish`. `IMediator` combines both.
`AddChdMediator` resolves `ISender` and `IPublisher` to the same instance as `IMediator`.

If you only know the request type at runtime, pass it as `object`:

```csharp
object request = new GetOrderQuery(5);
object? response = await mediator.Send(request);
```

`Publish` has the same `object` overload. Both throw `MissingHandlerException` when the type isn't known to the generated mediator.

## Parallel Notifications

To start all notification handlers at once and wait for them with `Task.WhenAll`, use the options overload:

```csharp
builder.Services.AddChdMediator(options =>
{
    options.NotificationPublishStrategy = NotificationPublishStrategy.Parallel;
});
```

The default value of `NotificationPublishStrategy` is `Sequential`. The same `ChdMediatorOptions` object has a `Lifetime` property, which defaults to `ServiceLifetime.Scoped`.

## Moving from MediatR

Most of the interfaces use the same names as in MediatR.

1. Replace `using MediatR;` and `using MediatR.Pipeline;` with `using Chd.Mediator;`.
2. Replace `AddMediatR(...)` with `AddChdMediator()`.

Differences to check when moving:

- Open generic request handlers are skipped with warning CHDM002. Use an open generic `IPipelineBehavior` for code shared by all requests.
- Only handlers in the project that calls `AddChdMediator` and its referenced projects are found. Assemblies loaded at runtime are not scanned.
- Handlers must be non-abstract classes with a public constructor.

## ✍️ Authors

- [Mehmet Yoldaş](https://www.linkedin.com/in/mehmet-yoldas/) - Linkedin

See also the list of [contributors](https://www.nuget.org/profiles/mehmetyoldas) who participated in this project.

## Acknowledgements

Issues and feedback are welcome in [Chd.Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials).

