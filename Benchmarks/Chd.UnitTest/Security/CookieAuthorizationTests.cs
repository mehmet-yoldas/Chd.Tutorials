#if NET10_0_OR_GREATER
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Chd.Security.Interfaces;

namespace Chd.UnitTest.Security;

[Collection("Security configuration")]
public class CookieAuthorizationTests : SecurityConfigurationTest
{
    [Fact]
    public async Task UseCookieAuthorization_WithoutSecurityConfig_BuildsApplication()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = Directory.GetCurrentDirectory()
        });
        builder.Configuration.Sources.Clear();
        builder.Services.AddControllers();

        var previous = Console.Out;
        using var output = new StringWriter();
        WebApplication app;
        try
        {
            Console.SetOut(output);
            app = builder.UseCookieAuthorization();
        }
        finally
        {
            Console.SetOut(previous);
        }

        await using (app)
        {
            using var scope = app.Services.CreateScope();
            Assert.NotNull(scope.ServiceProvider.GetService<ITokenService>());
            Assert.DoesNotContain("SecurityConfig", output.ToString());
            Assert.DoesNotContain("application.json", output.ToString());
        }
    }
}
#endif
