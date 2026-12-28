using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Requests;

namespace ChdRoslynMediator.Demo.Handlers;

public class CheckStockQueryHandler : IRequestHandler<CheckStockQuery, int>
{
    private readonly ProductStore _store;

    public CheckStockQueryHandler(ProductStore store) => _store = store;

    public async Task<int> Handle(CheckStockQuery request, CancellationToken cancellationToken)
    {
        // Pretend this calls a slow service. The token stops the wait.
        for (var i = 0; i < 10; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(100, cancellationToken);
        }

        return _store.Find(request.ProductId)?.Stock ?? 0;
    }
}
