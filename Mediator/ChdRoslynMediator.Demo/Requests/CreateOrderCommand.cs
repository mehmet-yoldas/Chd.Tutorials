using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;

namespace ChdRoslynMediator.Demo.Requests;

public record CreateOrderCommand(int ProductId, int Quantity) : IRequest<OrderResult>, IDemoRequest;
