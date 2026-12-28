using System.Diagnostics;
using Chd.Mediator;

namespace ChdRoslynMediator.Demo.Behaviors;

// Open generic behavior: runs for every request that implements IDemoRequest.
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ChdRoslynMediator.Demo.Requests.IDemoRequest
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Output is turned off: just continue.
        if (!DemoOutput.Enabled)
            return await next(cancellationToken);

        var name = typeof(TRequest).Name;
        DemoOutput.WriteLine($"    pipeline   LoggingBehavior start {name}");
        var stopwatch = Stopwatch.StartNew();

        TResponse response;
        try
        {
            response = await next(cancellationToken);
        }
        catch (Exception ex)
        {
            DemoOutput.WriteLine($"    pipeline   LoggingBehavior end {name} with {ex.GetType().Name} ({stopwatch.Elapsed.TotalMilliseconds:0.0} ms)");
            throw;
        }

        DemoOutput.WriteLine($"    pipeline   LoggingBehavior end {name} ({stopwatch.Elapsed.TotalMilliseconds:0.0} ms)");
        return response;
    }
}
