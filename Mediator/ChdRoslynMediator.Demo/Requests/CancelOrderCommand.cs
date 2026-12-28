using Chd.Mediator;

namespace ChdRoslynMediator.Demo.Requests;

// IRequest without a type argument means the request returns nothing.
public record CancelOrderCommand(int OrderId) : IRequest, IDemoRequest;
