using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Requests;

namespace ChdRoslynMediator.Demo.Handlers;

public class GetProductQueryHandler : IRequestHandler<GetProductQuery, ProductDto>
{
    private readonly ProductStore _store;

    public GetProductQueryHandler(ProductStore store) => _store = store;

    public Task<ProductDto> Handle(GetProductQuery request, CancellationToken cancellationToken)
        => Task.FromResult(_store.Find(request.Id) ?? throw new KeyNotFoundException($"Product {request.Id} not found."));
}
