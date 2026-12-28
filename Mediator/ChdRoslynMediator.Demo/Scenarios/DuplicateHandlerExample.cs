using Chd.Mediator;
using ChdRoslynMediator.Demo.Domain;
using ChdRoslynMediator.Demo.Requests;

namespace ChdRoslynMediator.Demo.Scenarios;

// Compile-time safety: a request can have only one handler.
// GetProductQuery already has GetProductQueryHandler. Uncomment the class below and build:
// the build fails with
//   error CHDM001: Request 'GetProductQuery' has more than one handler: GetProductQueryHandler, SecondGetProductQueryHandler.
// A mediator that finds handlers with reflection at runtime would start and pick one of them, or fail on the first call.

//public class SecondGetProductQueryHandler : IRequestHandler<GetProductQuery, ProductDto>
//{
//    public Task<ProductDto> Handle(GetProductQuery request, CancellationToken cancellationToken)
//        => Task.FromResult(new ProductDto(0, "", 0, 0));
//}
