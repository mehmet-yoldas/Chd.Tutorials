namespace ChdRoslynMediator.Demo.Benchmarks;

// The same request and handler written once for each library.
public record ChdPing(int Value) : Chd.Mediator.IRequest<int>;

public class ChdPingHandler : Chd.Mediator.IRequestHandler<ChdPing, int>
{
    public Task<int> Handle(ChdPing request, CancellationToken cancellationToken)
        => Task.FromResult(request.Value + 1);
}

public record MediatRPing(int Value) : MediatR.IRequest<int>;

public class MediatRPingHandler : MediatR.IRequestHandler<MediatRPing, int>
{
    public Task<int> Handle(MediatRPing request, CancellationToken cancellationToken)
        => Task.FromResult(request.Value + 1);
}
