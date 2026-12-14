using Demo.Client;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Configuration;

namespace Demo.PlaywrightTests.Utils;

/// <summary>
/// Calls the HTTP endpoint of the application directly, without its UI, as the user signed in to the given page
/// </summary>
internal sealed class MediatorClient : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly AsyncServiceScope _scope;

    private MediatorClient(ServiceProvider services)
    {
        _services = services;
        _scope = services.CreateAsyncScope();
        Mediator = _scope.ServiceProvider.GetRequiredService<IMediator>();
    }

    public IMediator Mediator { get; }

    /// <param name="page">Page whose cookies identify the user</param>
    /// <param name="configure">Optional changes of the client, e.g. actions the server does not know</param>
    public static async Task<MediatorClient> For(IPage page, Action<IMediatorConfigurator>? configure = null)
    {
        var cookies = await page.Context.CookiesAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_ =>
        {
            var http = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = new Uri(TestSettings.BaseUrl) };
            http.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies.Select(c => $"{c.Name}={c.Value}")));
            return http;
        });
        // The same contract settings as the WebAssembly client of the application
        var configurator = services.AddDemoMediatorClient();
        configure?.Invoke(configurator);
        return new MediatorClient(services.BuildServiceProvider());
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _services.DisposeAsync();
    }
}
