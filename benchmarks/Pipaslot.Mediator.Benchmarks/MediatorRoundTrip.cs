using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Benchmarks.Actions;
using Pipaslot.Mediator.Http;
using System.Net.Http.Json;
using IHost = Microsoft.Extensions.Hosting.IHost;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Measure a whole remote call: the client mediator sends the action to a real <c>UseMediator()</c> endpoint hosted in an
/// in-memory TestServer and deserializes the response. A regression on either side shows up here.
/// </summary>
/// <remarks>
/// The baseline posts the same payload with <see cref="HttpClient"/> to a minimal API endpoint doing the same work.
/// <see cref="MediatorClient"/> and <see cref="MediatorServer"/> measure each side alone.
/// </remarks>
[MemoryDiagnoser]
public class MediatorRoundTrip
{
    private const string MinimalApiPath = "/minimal";
    private IHost _host = null!;
    private HttpClient _httpClient = null!;
    private IMediator _mediator = null!;
    private readonly RequestAction _request = new("Hello World");

    [GlobalSetup]
    public async Task GlobalSetup()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureServices(services => services.AddMediatorServer()
                .AddActions([typeof(RequestAction)])
                .AddHandlers([typeof(RequestActionHandler)]))
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.Configure(app =>
                {
                    app.UseMediator();
                    app.UseRouting();
                    app.UseEndpoints(endpoints =>
                        endpoints.MapPost(MinimalApiPath, (RequestAction action) => new RequestActionResult(action.Message)));
                });
            })
            .Build();
        await _host.StartAsync();
        _httpClient = _host.GetTestClient();

        var clientServices = new ServiceCollection();
        clientServices.AddLogging();
        clientServices.AddSingleton(_httpClient);
        clientServices.AddMediatorClient(o => o.AddContextAccessor = false).AddActions([typeof(RequestAction)]);
        _mediator = clientServices.BuildServiceProvider().GetRequiredService<IMediator>();

        await HttpClient();
        await Mediator();
    }

    [GlobalCleanup]
    public async Task GlobalCleanup()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    [Benchmark(Baseline = true)]
    public async Task HttpClient()
    {
        var response = await _httpClient.PostAsJsonAsync(MinimalApiPath, _request);
        var result = await response.Content.ReadFromJsonAsync<RequestActionResult>();
        if (result?.Message != _request.Message)
        {
            throw new InvalidOperationException($"Unexpected response: {result}");
        }
    }

    [Benchmark]
    public async Task Mediator()
    {
        var response = await _mediator.Execute(_request);
        if (response.Failure || response.Result.Message != _request.Message)
        {
            throw new InvalidOperationException($"Unexpected response: {response.GetErrorMessage()}");
        }
    }
}
