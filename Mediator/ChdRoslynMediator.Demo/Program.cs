using Chd.Mediator;
using ChdRoslynMediator.Demo.Benchmarks;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace ChdRoslynMediator.Demo;

internal class Program
{
    static async Task Main()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ProductStore>();

        // One line registers IMediator and every handler and pipeline behavior found at compile time.
        services.AddChdMediator();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        Header("1. Send a query and get a response");
        var product = await mediator.Send(new GetProductQuery(1));
        Console.WriteLine($"    result     {product.Name}, {product.Price:0.00}, stock {product.Stock}");

        Header("2. Send a command, pipeline behaviors, publish a notification");
        var order = await mediator.Send(new CreateOrderCommand(2, 3));
        Console.WriteLine($"    result     order {order.OrderId}, total {order.Total:0.00}");

        Header("3. Validation behavior stops an invalid command");
        try
        {
            await mediator.Send(new CreateOrderCommand(3, 50));
        }
        catch (OrderValidationException ex)
        {
            Console.WriteLine($"    rejected   {ex.Message}");
        }

        Header("4. Send a command without a response");
        await mediator.Send(new CancelOrderCommand(order.OrderId));

        Header("5. CancellationToken reaches the handler");
        using (var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(250)))
        {
            try
            {
                await mediator.Send(new CheckStockQuery(1), cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("    cancelled  CheckStockQuery stopped after 250 ms");
            }
        }

        Header("6. Benchmark: 100,000 Send calls without pipeline, median of 5 rounds");
        var results = await DispatchBenchmark.RunAsync();
        Console.WriteLine($"    {"Library",-22} {"ns / call",10} {"bytes / call",13}");
        foreach (var r in results)
            Console.WriteLine($"    {r.Name,-22} {r.NanosecondsPerCall,10:0} {r.BytesPerCall,13:0}");
        var chdResult = results[0];
        var mediatRResult = results[1];
        var speed = mediatRResult.NanosecondsPerCall / chdResult.NanosecondsPerCall;
        var bytes = mediatRResult.BytesPerCall - chdResult.BytesPerCall;
        Console.WriteLine(speed >= 1
            ? $"    Chd.Mediator.Roslyn is {speed:0.0}x faster"
            : $"    Chd.Mediator.Roslyn is {1 / speed:0.0}x slower");
        Console.WriteLine(bytes >= 0
            ? $"    Chd.Mediator.Roslyn allocates {bytes:0} bytes less per call"
            : $"    Chd.Mediator.Roslyn allocates {-bytes:0} bytes more per call");

        Header("7. Chd.Mediator.Roslyn and MediatR");
        Console.WriteLine("    License                 MIT, free                  MediatR 13+ needs a commercial license");
        Console.WriteLine("    Handler lookup          generated at compile time  reflection and assembly scanning");
        Console.WriteLine("    DI registration         AddChdMediator()           AddMediatR(cfg => cfg.RegisterServicesFrom...)");
        Console.WriteLine("    Native AOT              supported                  trimming and AOT warnings");
        Console.WriteLine("    Two handlers, one req.  build error CHDM001        found at runtime");
        Console.WriteLine();
        Console.WriteLine("    Coming from MediatR: the interfaces have the same names (IRequest<T>, IRequestHandler<,>,");
        Console.WriteLine("    INotification, INotificationHandler<>, IPipelineBehavior<,>, IMediator).");
        Console.WriteLine("    In most files only the using line changes: using MediatR;  ->  using Chd.Mediator;");
    }

    static void Header(string title)
    {
        Console.WriteLine();
        Console.WriteLine(title);
        Console.WriteLine(new string('-', title.Length));
    }
}
