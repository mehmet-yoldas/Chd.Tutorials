using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chd.Security.DTOs;
using Chd.Security.Services;
using Microsoft.Extensions.Configuration;

namespace Chd.UnitTest.Security;

public class TokenServiceTests
{
    private static TokenService CreateService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "https://issuer.test",
                ["Jwt:Audience"] = "https://audience.test",
                ["Jwt:Key"] = "super-secret-signing-key-at-least-32-bytes-long!"
            })
            .Build();
        return new TokenService(config);
    }

    [Fact]
    public void BuildToken_TimeSpanOverload_SetsExpectedLifetime()
    {
        var service = CreateService();
        var user = new UserDTO { UserName = "alice", Roles = new List<string> { "admin" } };

        var before = DateTime.UtcNow;
        var jwt = service.BuildToken(user, TimeSpan.FromSeconds(45));
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(jwt);

        var remaining = parsed.ValidTo - before;
        Assert.InRange(remaining.TotalSeconds, 35, 55);
    }

    [Fact]
    public void BuildToken_NullRoles_DoesNotThrow()
    {
        var service = CreateService();
        var user = new UserDTO { UserName = "bob", Roles = null! };

        var jwt = service.BuildToken(user, TimeSpan.FromMinutes(5));
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(jwt);

        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Name && c.Value == "bob");
        Assert.DoesNotContain(parsed.Claims, c => c.Type == ClaimTypes.Role);
    }

    [Fact]
    public void BuildToken_LegacyIntOverload_KeepsMinutesSemantics()
    {
        var service = CreateService();
        var user = new UserDTO { UserName = "carol", Roles = new List<string> { "editor" } };

        var before = DateTime.UtcNow;
        var jwt = service.BuildToken(user, 10);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(jwt);

        var remaining = parsed.ValidTo - before;
        Assert.InRange(remaining.TotalMinutes, 9.5, 10.5);
    }
}
