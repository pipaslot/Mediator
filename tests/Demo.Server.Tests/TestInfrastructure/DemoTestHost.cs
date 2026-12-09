using Demo.Client;
using Demo.Server.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Demo.Server.Tests.TestInfrastructure;

/// <summary>
/// The real Demo.Server (its <c>Program.cs</c>) in an in-memory server, called through the real client configuration of the
/// Demo (<see cref="DemoMediatorExtensions.AddDemoMediatorClient"/>). The same principle as <c>MediatorTestHost</c> of
/// Pipaslot.Mediator.Http.Tests, but the configuration under test is the one of the Demo, not one written by the test.
/// </summary>
/// <remarks>
/// Shared by the tests of a class (<see cref="IClassFixture{TFixture}"/>), so the ticket store is shared too: a test works
/// with a ticket it created itself, see <see cref="DemoClient.CreateTicket"/>.
/// </remarks>
public sealed class DemoTestHost : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();

    /// <summary>Services of the server, the application starts on first access.</summary>
    public IServiceProvider ServerServices => _factory.Services;

    /// <summary>
    /// Plain HTTP client of the server, for requests the mediator client would never send.
    /// </summary>
    /// <param name="userName">One of <see cref="DemoUsers.RolesByName"/> to sign in, <c>null</c> for an anonymous client.</param>
    public HttpClient CreateHttpClient(string? userName = null)
    {
        var http = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        if (userName is not null)
        {
            http.DefaultRequestHeaders.Add("Cookie", CreateAuthenticationCookie(userName));
        }

        return http;
    }

    /// <summary>
    /// Mediator client configured as the WebAssembly client of the Demo, sending every action over HTTP to the server.
    /// </summary>
    /// <param name="userName">One of <see cref="DemoUsers.RolesByName"/> to sign in, <c>null</c> for an anonymous client.</param>
    public DemoClient CreateClient(string? userName = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(CreateHttpClient(userName));
        services.AddDemoMediatorClient();
        return new DemoClient(services.BuildServiceProvider());
    }

    /// <summary>
    /// The cookie a browser gets from the sign-in page: a new server session of the user, protected by the keys of the server.
    /// It passes through the same validation as a real one, including the check of a revoked session.
    /// </summary>
    private string CreateAuthenticationCookie(string userName)
    {
        var sessions = ServerServices.GetRequiredService<UserSessionStore>();
        var principal = DemoUsers.CreatePrincipal(userName, sessions.Start(userName));
        var options = ServerServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var ticket = new AuthenticationTicket(principal, CookieAuthenticationDefaults.AuthenticationScheme);
        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
    }

    public void Dispose()
    {
        _factory.Dispose();
    }
}
