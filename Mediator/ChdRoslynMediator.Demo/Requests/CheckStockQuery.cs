using Chd.Mediator;

namespace ChdRoslynMediator.Demo.Requests;

// Used to show that the CancellationToken reaches the handler.
public record CheckStockQuery(int ProductId) : IRequest<int>, IDemoRequest;
