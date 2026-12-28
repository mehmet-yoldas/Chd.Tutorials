using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Requests;

namespace ChdRoslynMediator.Demo.Handlers;

public class CancelOrderCommandHandler : IRequestHandler<CancelOrderCommand>
{
    private readonly ProductStore _store;

    public CancelOrderCommandHandler(ProductStore store) => _store = store;

    public Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var cancelled = _store.CancelOrder(request.OrderId);
        Console.WriteLine(cancelled
            ? $"    handler    order {request.OrderId} cancelled"
            : $"    handler    order {request.OrderId} not found");
        return Task.CompletedTask;
    }
}
