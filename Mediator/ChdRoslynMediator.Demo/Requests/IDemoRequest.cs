using Chd.Mediator;

namespace ChdRoslynMediator.Demo.Requests;

// Marks the requests of this demo. LoggingBehavior runs for these requests only,
// so the benchmark request is dispatched without a pipeline.
public interface IDemoRequest : IBaseRequest
{
}
