using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Notifications;
using ChdRoslynMediator.Demo.Requests;

namespace ChdRoslynMediator.Demo.Handlers;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderResult>
{
    private readonly ProductStore _store;
    private readonly IMediator _mediator;

    public CreateOrderCommandHandler(ProductStore store, IMediator mediator)
    {
        _store = store;
        _mediator = mediator;
    }

    public async Task<OrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var product = _store.Find(request.ProductId)!;
        var orderId = _store.CreateOrder(request.ProductId, request.Quantity);
        var result = new OrderResult(orderId, request.ProductId, request.Quantity, product.Price * request.Quantity);

        Console.WriteLine($"    handler    order {orderId} created");

        // The handler publishes a notification; every handler of that notification is called.
        await _mediator.Publish(new OrderCreatedNotification(orderId, request.ProductId, request.Quantity), cancellationToken);

        return result;
    }
}
