using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;

namespace ChdRoslynMediator.Demo.Notifications;

public class UpdateInventoryNotificationHandler : INotificationHandler<OrderCreatedNotification>
{
    private readonly ProductStore _store;

    public UpdateInventoryNotificationHandler(ProductStore store) => _store = store;

    public Task Handle(OrderCreatedNotification notification, CancellationToken cancellationToken)
    {
        var stock = _store.Find(notification.ProductId)?.Stock ?? 0;
        Console.WriteLine($"    notify     inventory updated, product {notification.ProductId} stock is now {stock}");
        return Task.CompletedTask;
    }
}
