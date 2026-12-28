using Chd.Mediator;

namespace ChdRoslynMediator.Demo.Notifications;

public record OrderCreatedNotification(int OrderId, int ProductId, int Quantity) : INotification;
