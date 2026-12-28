using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Requests;

namespace ChdRoslynMediator.Demo.Behaviors;

// Closed behavior: runs only for CreateOrderCommand.
public class OrderValidationBehavior : IPipelineBehavior<CreateOrderCommand, OrderResult>
{
    private readonly ProductStore _store;

    public OrderValidationBehavior(ProductStore store) => _store = store;

    public Task<OrderResult> Handle(CreateOrderCommand request, RequestHandlerDelegate<OrderResult> next, CancellationToken cancellationToken)
    {
        DemoOutput.WriteLine($"    pipeline   OrderValidationBehavior checking product {request.ProductId}, quantity {request.Quantity}");

        if (request.Quantity <= 0)
            throw new OrderValidationException("Quantity must be greater than zero.");

        var product = _store.Find(request.ProductId)
            ?? throw new OrderValidationException($"Product {request.ProductId} does not exist.");

        if (product.Stock < request.Quantity)
            throw new OrderValidationException($"Only {product.Stock} items of {product.Name} are in stock.");

        return next(cancellationToken);
    }
}
