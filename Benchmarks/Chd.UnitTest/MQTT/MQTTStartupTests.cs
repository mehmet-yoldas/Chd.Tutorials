using Chd.MQTT;
using Chd.MQTT.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MQTTnet.Client;
using MQTTnet.Server;

namespace Chd.UnitTest.MQTT;

[CollectionDefinition("MQTT configuration", DisableParallelization = true)]
public class MQTTConfigurationCollection { }

[Collection("MQTT configuration")]
public sealed class MQTTStartupTests : IDisposable
{
    private readonly string _previousDirectory;
    private readonly string _directory;

    public MQTTStartupTests()
    {
        _previousDirectory = Directory.GetCurrentDirectory();
        _directory = Path.Combine(Path.GetTempPath(), "chd-mqtt-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "appsettings.json"),
            """{"MQTT":{"Host":"127.0.0.1","Port":"1883","UserName":"test","Password":"test"}}""");
        Directory.SetCurrentDirectory(_directory);
    }

    [Fact]
    public void AddMQTTServer_CreatesHandlerWithInjectedServices()
    {
        var services = new ServiceCollection();
        var singleton = new SingletonService();
        services.AddSingleton(singleton);
        services.AddScoped<ScopedService>();
        services.AddMQTTServer<InjectedHandler, MQTTServerServiceBase>("temperature");

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        var handler = Assert.Single(provider.GetServices<IHostedService>().OfType<MQTTClientServiceBase>());
        var injected = Assert.IsType<InjectedHandler>(handler);
        Assert.Equal("temperature", injected.Topic);
        Assert.Same(singleton, injected.Service);

        using var scope = injected.ScopeFactory.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ScopedService>());
    }

    [Fact]
    public void AddMQTTServer_RepeatedCalls_RegisterOneBrokerAndMultipleHandlers()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new SingletonService());
        services.AddMQTTServer<TopicHandler, MQTTServerServiceBase>("temperature");
        services.AddMQTTServer<InjectedHandler, MQTTServerServiceBase>("humidity");
        services.AddMQTTServer<TopicHandler, MQTTServerServiceBase>("sensors/#");

        Assert.Single(services, x => x.ServiceType == typeof(MqttServer));
        Assert.Single(services, x => x.ServiceType == typeof(MqttClientOptions));

        using var provider = services.BuildServiceProvider();
        var hosted = provider.GetServices<IHostedService>().ToList();

        Assert.Single(hosted.OfType<MQTTServerServiceBase>());
        Assert.Equal(
            new[] { "temperature", "humidity", "sensors/#" },
            hosted.OfType<MQTTClientServiceBase>().Select(x => x.Topic));
    }

    [Fact]
    public void AddMQTTServer_HandlerWithTopicConstructor_StillWorks()
    {
        var services = new ServiceCollection();
        services.AddMQTTServer<TopicHandler, MQTTServerServiceBase>("temperature");

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        var handler = Assert.Single(provider.GetServices<IHostedService>().OfType<MQTTClientServiceBase>());
        Assert.IsType<TopicHandler>(handler);
        Assert.Equal("temperature", handler.Topic);
        Assert.Same(handler, provider.GetServices<IHostedService>().OfType<MQTTClientServiceBase>().Single());
    }

    public void Dispose()
    {
        Directory.SetCurrentDirectory(_previousDirectory);
        try { Directory.Delete(_directory, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private sealed class SingletonService { }
    private sealed class ScopedService { }

    private sealed class TopicHandler(string topic) : MQTTClientServiceBase(topic) { }

    private sealed class InjectedHandler(
        string topic,
        SingletonService service,
        IServiceScopeFactory scopeFactory) : MQTTClientServiceBase(topic)
    {
        public SingletonService Service => service;
        public IServiceScopeFactory ScopeFactory => scopeFactory;
    }
}
