using Chd.Mediator;

namespace ChdRoslynMediator.Demo.Notifications;

public class SendEmailNotificationHandler : INotificationHandler<OrderCreatedNotification>
{
    public Task Handle(OrderCreatedNotification notification, CancellationToken cancellationToken)
    {
        Console.WriteLine($"    notify     confirmation email sent for order {notification.OrderId}");
        return Task.CompletedTask;
    }
}
