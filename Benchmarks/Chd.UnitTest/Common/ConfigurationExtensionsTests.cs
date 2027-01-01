using Microsoft.Extensions.Configuration;

namespace Chd.UnitTest.Common;

[CollectionDefinition("Console output", DisableParallelization = true)]
public class ConsoleOutputCollection { }

[Collection("Console output")]
public class ConfigurationExtensionsTests
{
    public class TestConfig
    {
        public string? Name { get; set; }
        public string? Host { get; set; }
    }

    [Fact]
    public void GetEnvirementVariables_MissingSection_ReturnsNullAndWritesInstructions()
    {
        var configuration = new ConfigurationBuilder().Build();
        var previous = Console.Out;
        using var output = new StringWriter();
        TestConfig? result;
        try
        {
            Console.SetOut(output);
            result = configuration.GetEnvirementVariables<TestConfig>();
        }
        finally
        {
            Console.SetOut(previous);
        }

        Assert.Null(result);
        var message = output.ToString();
        Assert.Contains("TestConfig", message);
        Assert.Contains("\"Name\"", message);
        Assert.Contains("\"Host\"", message);
    }

    [Fact]
    public void GetEnvirementVariables_ExistingSection_BindsValues()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TestConfig:Name"] = "sample",
                ["TestConfig:Host"] = "localhost"
            })
            .Build();

        var result = configuration.GetEnvirementVariables<TestConfig>();

        Assert.NotNull(result);
        Assert.Equal("sample", result.Name);
        Assert.Equal("localhost", result.Host);
    }
}
