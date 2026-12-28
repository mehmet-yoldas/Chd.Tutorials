using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;

namespace ChdRoslynMediator.Demo.Requests;

public record GetProductQuery(int Id) : IRequest<ProductDto>, IDemoRequest;
