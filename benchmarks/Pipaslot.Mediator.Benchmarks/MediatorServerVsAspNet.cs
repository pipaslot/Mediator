using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Benchmarks.Actions;
using Pipaslot.Mediator.Http;
using System.Text.Json;
using IHost = Microsoft.Extensions.Hosting.IHost;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Compare the full ASP.NET Core request cost (in-memory TestServer) of the mediator endpoint with a raw middleware,
/// a minimal API endpoint and a controller doing the same no-op work
/// </summary>
[MemoryDiagnoser]
public class MediatorServerVsAspNet
{
    private IHost _host = null!;
    private HttpClient _client = null!;
    private StringContent _aspnetContent = new(@"{}");

    private StringContent _mediatorContent =
        new(@"{ ""$type"":""Pipaslot.Mediator.Benchmarks.Actions.MessageAction, Pipaslot.Mediator.Benchmarks"" }");

    [GlobalSetup]
    public async Task GlobalSetup()
    {
        var builder = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.Configure(app =>
                {
                    app.Map("/middleware", builder => builder.UseMiddleware<DummyMiddleware>());
                    app.UseMediator();
                    app.UseRouting();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapPost("/minimal", async (IDummyService service) =>
                        {
                            await service.DoSomethingAsync();
                            return new MediatorResponse(true, []);
                        });

                        endpoints.MapControllers();
                    });
                });
            });
        builder.ConfigureServices(services =>
        {
            services.AddControllers();
            services.AddScoped<IDummyService, DummyService>();

            services.AddMediatorServer()
                .AddActions([typeof(MessageAction)])
                .AddHandlers([typeof(MessageActionHandler)]);
        });
        _host = builder.Build();

        await _host.StartAsync();
        _client = _host.GetTestClient();
        // Sent to every endpoint so all of them pay the same header cost; the mediator rejects a POST without it when RequireClientHeader is on
        _client.DefaultRequestHeaders.Add(MediatorConstants.ClientHeaderName, "1");

        var response = await _client.PostAsync(MediatorConstants.Endpoint, _mediatorContent);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode || !body.Contains(@"""Success"":true"))
        {
            throw new InvalidOperationException($"{nameof(Mediator)} does not measure a successful call: {(int)response.StatusCode} {body}");
        }
    }

    [GlobalCleanup]
    public async Task GlobalCleanup()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    [Benchmark(Baseline = true)]
    public async Task Middleware()
    {
        var response = await _client.PostAsync("/middleware", _aspnetContent);
        response.EnsureSuccessStatusCode();
        _ = await response.Content.ReadAsStringAsync();
    }

    [Benchmark]
    public async Task MinimalApi()
    {
        var response = await _client.PostAsync("/minimal", _aspnetContent);
        response.EnsureSuccessStatusCode();
        _ = await response.Content.ReadAsStringAsync();
    }

    [Benchmark]
    public async Task Controller()
    {
        var response = await _client.PostAsync("/Dummy", _aspnetContent);
        response.EnsureSuccessStatusCode();
        _ = await response.Content.ReadAsStringAsync();
    }

    [Benchmark]
    public async Task Mediator()
    {
        var response = await _client.PostAsync(MediatorConstants.Endpoint, _mediatorContent);
        response.EnsureSuccessStatusCode();
        _ = await response.Content.ReadAsStringAsync();
    }
}

public interface IDummyService
{
    Task DoSomethingAsync();
}

public class DummyService : IDummyService
{
    public Task DoSomethingAsync() => Task.CompletedTask;
}

public class DummyMiddleware(RequestDelegate next, IDummyService service)
{
    public async Task Invoke(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments(""))
        {
            await service.DoSomethingAsync();
            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new MediatorResponse(true, [])));
        }
        else
        {
            await next(context);
        }
    }
}

[ApiController]
[Route("[controller]")]
public class DummyController(IDummyService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post()
    {
        await service.DoSomethingAsync();
        return new JsonResult(new MediatorResponse(true, []));
    }
}