#if NET10_0_OR_GREATER
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Chd.Security;
using Chd.Security.DTOs;
using Chd.Security.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Chd.UnitTest.Security;

[CollectionDefinition("Security configuration", DisableParallelization = true)]
public class SecurityConfigurationCollection { }

public abstract class SecurityConfigurationTest : IDisposable
{
    private readonly string _previousDirectory;
    private readonly string _directory;
    private readonly List<string> _previousIps;

    protected SecurityConfigurationTest()
    {
        _previousDirectory = Directory.GetCurrentDirectory();
        _previousIps = new List<string>(AppSettings.AllowedIPs);
        _directory = Path.Combine(Path.GetTempPath(), "chd-security-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        SetAllowedIPs();
        SetConfiguration(new { });
        Directory.SetCurrentDirectory(_directory);
    }

    protected void SetConfiguration(object configuration) =>
        File.WriteAllText(Path.Combine(_directory, "appsettings.json"), JsonSerializer.Serialize(configuration));

    protected static void SetAllowedIPs(params string[] ips)
    {
        if (AppSettings.AllowedIPs == null)
        {
            typeof(AppSettings).GetProperty(nameof(AppSettings.AllowedIPs))!
                .SetValue(null, new List<string>());
        }
        AppSettings.AllowedIPs!.Clear();
        AppSettings.AllowedIPs.AddRange(ips);
        Chd.Security.Middlewares.ApplicationOptions.whitelist = null;
    }

    public virtual void Dispose()
    {
        Directory.SetCurrentDirectory(_previousDirectory);
        SetAllowedIPs(_previousIps.ToArray());
        Chd.Security.Middlewares.ApplicationOptions.TrustForwardedHeaders = true;
        try { Directory.Delete(_directory, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

[Collection("Security configuration")]
public class IpFilterMiddlewareTests : SecurityConfigurationTest
{
    private static async Task<(bool Allowed, int Status)> SendAsync(string remoteIp, string? forwardedFor, bool? trustForwardedHeaders = null)
    {
        var services = new ServiceCollection();
        services.AddOptions();
        using var provider = services.BuildServiceProvider();
        var app = new ApplicationBuilder(provider);

        if (trustForwardedHeaders.HasValue)
            app.UseIPFilter(null, trustForwardedHeaders.Value);
        else
            app.UseIPFilter();

        bool called = false;
        app.Run(_ => { called = true; return Task.CompletedTask; });
        var pipeline = app.Build();

        var context = new DefaultHttpContext { RequestServices = provider };
        context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        if (forwardedFor != null)
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;

        await pipeline(context);
        return (called, context.Response.StatusCode);
    }

    [Fact]
    public async Task Default_KeepsTrustingForwardedHeaders_ForBackwardCompatibility()
    {
        SetAllowedIPs("192.0.2.10");

        var result = await SendAsync("203.0.113.5", "192.0.2.10");

        Assert.True(Chd.Security.Middlewares.ApplicationOptions.TrustForwardedHeaders);
        Assert.True(result.Allowed);
    }

    [Fact]
    public async Task UntrustedForwardedHeaders_UsesConnectionAddress()
    {
        SetAllowedIPs("192.0.2.10");

        var spoofed = await SendAsync("203.0.113.5", "192.0.2.10", trustForwardedHeaders: false);
        var direct = await SendAsync("192.0.2.10", "203.0.113.5", trustForwardedHeaders: false);

        Assert.False(spoofed.Allowed);
        Assert.Equal(403, spoofed.Status);
        Assert.True(direct.Allowed);
    }

    [Fact]
    public async Task TrustedForwardedHeaders_UsesFirstForwardedAddress()
    {
        SetAllowedIPs("192.0.2.10");

        var allowed = await SendAsync("203.0.113.5", " 192.0.2.10 , 198.51.100.7", trustForwardedHeaders: true);
        var blocked = await SendAsync("192.0.2.10", "198.51.100.7, 192.0.2.10", trustForwardedHeaders: true);
        var noHeader = await SendAsync("192.0.2.10", null, trustForwardedHeaders: true);

        Assert.True(allowed.Allowed);
        Assert.False(blocked.Allowed);
        Assert.Equal(403, blocked.Status);
        Assert.True(noHeader.Allowed);
    }

    [Fact]
    public async Task EmptyWhitelist_BlocksEveryone()
    {
        SetAllowedIPs();

        var result = await SendAsync("192.0.2.10", null);

        Assert.False(result.Allowed);
        Assert.Equal(403, result.Status);
    }
}

[Collection("Security configuration")]
public class SecurityContextTests : SecurityConfigurationTest
{
    private sealed class TestController : Controller { }

    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public ClaimsPrincipal? Principal { get; private set; }
        public string? Scheme { get; private set; }
        public int SignIns { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            Principal = principal;
            Scheme = scheme;
            SignIns++;
            return Task.CompletedTask;
        }
    }

    private static UserModel Credentials() => new() { UserName = "alice", Password = "secret", ApplicationName = "test" };

    private static Controller ControllerFor(HttpContext context) =>
        new TestController { ControllerContext = new ControllerContext { HttpContext = context } };

    [Fact]
    public async Task CookieLogin_AssignsOnlyUserRoles()
    {
        var auth = new FakeAuthenticationService();
        using var provider = new ServiceCollection().AddSingleton<IAuthenticationService>(auth).BuildServiceProvider();
        var controller = ControllerFor(new DefaultHttpContext { RequestServices = provider });

        var ok = await SecurityContext.LoginCookieAuthentitation(controller, Credentials(),
            _ => new UserDTO { UserName = "alice", Roles = new List<string> { "editor", "", "reader" } });

        Assert.True(ok);
        Assert.Equal("Cookies", auth.Scheme);
        Assert.Equal("alice", auth.Principal!.Identity!.Name);
        Assert.Equal(new[] { "editor", "reader" }, auth.Principal.FindAll(ClaimTypes.Role).Select(c => c.Value));
        Assert.False(auth.Principal.IsInRole("manager"));
    }

    [Fact]
    public async Task CookieLogin_NullRoles_SignsInWithoutRoles()
    {
        var auth = new FakeAuthenticationService();
        using var provider = new ServiceCollection().AddSingleton<IAuthenticationService>(auth).BuildServiceProvider();
        var controller = ControllerFor(new DefaultHttpContext { RequestServices = provider });

        var ok = await SecurityContext.LoginCookieAuthentitation(controller, Credentials(),
            _ => new UserDTO { UserName = "alice", Roles = null! });

        Assert.True(ok);
        Assert.Empty(auth.Principal!.FindAll(ClaimTypes.Role));
    }

    [Fact]
    public async Task CookieLogin_InvalidUserOrMissingCredentials_DoesNotSignIn()
    {
        var auth = new FakeAuthenticationService();
        using var provider = new ServiceCollection().AddSingleton<IAuthenticationService>(auth).BuildServiceProvider();
        var controller = ControllerFor(new DefaultHttpContext { RequestServices = provider });

        Assert.False(await SecurityContext.LoginCookieAuthentitation(controller, Credentials(), _ => null!));
        Assert.False(await SecurityContext.LoginCookieAuthentitation(controller,
            new UserModel { UserName = "alice", Password = "", ApplicationName = "test" },
            _ => throw new InvalidOperationException("Should not validate")));
        Assert.Equal(0, auth.SignIns);
    }

    [Theory]
    [InlineData("token-123", "token-123")]
    [InlineData("Error", "")]
    public async Task Login_PostsCredentialsAndStoresReturnedToken(string response, string expected)
    {
        var portProbe = new TcpListener(IPAddress.Loopback, 0);
        portProbe.Start();
        var port = ((IPEndPoint)portProbe.LocalEndpoint).Port;
        portProbe.Stop();

        var url = $"http://127.0.0.1:{port}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(url);
        listener.Start();
        SetConfiguration(new { Jwt = new { Issuer = url } });

        var server = Task.Run(async () =>
        {
            var request = await listener.GetContextAsync();
            using var reader = new StreamReader(request.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();
            var method = request.Request.HttpMethod;
            var bytes = Encoding.UTF8.GetBytes(response);
            request.Response.ContentLength64 = bytes.Length;
            await request.Response.OutputStream.WriteAsync(bytes);
            request.Response.Close();
            return (HttpMethod: method, Body: body);
        });

        var session = new FakeSession();
        var context = new DefaultHttpContext();
        context.Features.Set<Microsoft.AspNetCore.Http.Features.ISessionFeature>(new FakeSessionFeature { Session = session });

        var token = await SecurityContext.Login(ControllerFor(context), Credentials());
        var received = await server.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(expected, token);
        Assert.Equal("POST", received.HttpMethod);
        using var json = JsonDocument.Parse(received.Body);
        Assert.Contains(json.RootElement.EnumerateObject(), p =>
            p.Name.Equals("UserName", StringComparison.OrdinalIgnoreCase) && p.Value.GetString() == "alice");

        if (expected.Length > 0)
            Assert.Equal(expected, session.GetString("Token"));
        else
            Assert.Empty(session.Keys);
    }

    [Fact]
    public async Task Login_MissingCredentials_ReturnsEmpty()
    {
        var controller = ControllerFor(new DefaultHttpContext());
        var result = await SecurityContext.Login(controller, new UserModel { UserName = "", Password = "secret", ApplicationName = "test" });
        Assert.Equal("", result);
    }

    private sealed class FakeSessionFeature : Microsoft.AspNetCore.Http.Features.ISessionFeature
    {
        public ISession Session { get; set; } = null!;
    }

    private sealed class FakeSession : ISession
    {
        private readonly Dictionary<string, byte[]> _values = new();
        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _values.Keys;
        public void Clear() => _values.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _values.Remove(key);
        public void Set(string key, byte[] value) => _values[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _values.TryGetValue(key, out value!);
    }
}
#endif
