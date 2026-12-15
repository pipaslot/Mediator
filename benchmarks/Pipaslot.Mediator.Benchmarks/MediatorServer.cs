﻿using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Benchmarks.Actions;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Http;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Serialization;
using System.Net;
using System.Text;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Measure an overall mediator performance including HTTP request processing on the server side
/// </summary>
/// <remarks>
/// Every invocation gets a fresh <see cref="HttpContext"/> because the middleware consumes (and disposes) the request body.
/// <see cref="GlobalSetup"/> runs each scenario once and fails when it does not end with a successful response, so the
/// benchmark cannot silently measure an error path.
/// </remarks>
[MemoryDiagnoser]
public class MediatorServer
{
    private const string MessageJson = @"{ ""$type"":""Pipaslot.Mediator.Benchmarks.Actions.MessageAction, Pipaslot.Mediator.Benchmarks"" }";

    private const string RequestJson =
        @"{ ""$type"":""Pipaslot.Mediator.Benchmarks.Actions.RequestAction, Pipaslot.Mediator.Benchmarks"", ""Message"":""Hello World"" }";

    private IServiceProvider _serviceProvider = null!;
    private MediatorMiddleware _middleware = null!;
    private readonly byte[] _messageBody = Encoding.UTF8.GetBytes(MessageJson);
    private readonly byte[] _requestBody = Encoding.UTF8.GetBytes(RequestJson);
    private readonly QueryString _messageQuery = CreateQuery(MessageJson);
    private readonly QueryString _requestQuery = CreateQuery(RequestJson);

    [GlobalSetup]
    public async Task GlobalSetup()
    {
        var services = new ServiceCollection();
        services.AddMediatorServer(o => o.HttpGetConditions.Allow(_ => true))
            .AddActions([typeof(MessageAction), typeof(RequestAction)])
            .AddHandlers([typeof(MessageActionHandler), typeof(RequestActionHandler)]);

        _serviceProvider = services.BuildServiceProvider();

        _middleware = new MediatorMiddleware(
            _ => Task.CompletedTask, // next middleware
            _serviceProvider.GetRequiredService<ServerMediatorOptions>(),
            _serviceProvider.GetRequiredService<IContractSerializer>(),
            _serviceProvider.GetRequiredService<MediatorConfigurator>());

        await VerifySuccess(nameof(PostMessage), CreatePost(_messageBody));
        await VerifySuccess(nameof(PostRequest), CreatePost(_requestBody));
        await VerifySuccess(nameof(GetMessage), CreateGet(_messageQuery));
        await VerifySuccess(nameof(GetRequest), CreateGet(_requestQuery));
    }

    [Benchmark]
    public Task PostMessage() => _middleware.Invoke(CreatePost(_messageBody));

    [Benchmark]
    public Task PostRequest() => _middleware.Invoke(CreatePost(_requestBody));

    [Benchmark]
    public Task GetMessage() => _middleware.Invoke(CreateGet(_messageQuery));

    [Benchmark]
    public Task GetRequest() => _middleware.Invoke(CreateGet(_requestQuery));

    private DefaultHttpContext CreatePost(byte[] body)
    {
        var context = CreateContext("POST");
        context.Request.ContentType = "application/json";
        context.Request.Headers[MediatorConstants.ClientHeaderName] = "1";
        context.Request.Body = new MemoryStream(body, writable: false);
        return context;
    }

    private DefaultHttpContext CreateGet(QueryString query)
    {
        var context = CreateContext("GET");
        context.Request.QueryString = query;
        return context;
    }

    private DefaultHttpContext CreateContext(string method) => new()
    {
        RequestServices = _serviceProvider,
        Request = { Method = method, Path = MediatorConstants.Endpoint },
        Response = { Body = new MemoryStream() }
    };

    private static QueryString CreateQuery(string actionJson)
        => new($"?{MediatorConstants.ActionQueryParamName}={WebUtility.UrlEncode(actionJson)}");

    private async Task VerifySuccess(string scenario, DefaultHttpContext context)
    {
        await _middleware.Invoke(context);
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        if (context.Response.StatusCode != (int)HttpStatusCode.OK || !body.Contains(@"""Success"":true"))
        {
            throw new InvalidOperationException($"{scenario} does not measure a successful call: {context.Response.StatusCode} {body}");
        }
    }
}
