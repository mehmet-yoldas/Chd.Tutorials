using Chd.Coordination.Abstractions;
using Chd.Coordination.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace Chd.UnitTest;

public class CoordinationRegistrationTests
{
    [Fact]
    public void AddCoordination_ResolvesRegisteredServices()
    {
        var services = new ServiceCollection();
        services.AddCoordination(opt =>
        {
            opt.RedisConnectionString = "localhost:3334,abortConnect=false";
        });

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<ICoordinator>());
        Assert.NotNull(provider.GetRequiredService<IDistributedLock>());
        Assert.NotNull(provider.GetRequiredService<IIdempotency>());
        Assert.NotNull(provider.GetRequiredService<ISagaCoordinator>());
    }
}
