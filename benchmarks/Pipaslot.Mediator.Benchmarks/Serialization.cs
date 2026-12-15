using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Microsoft.Extensions.DependencyInjection;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Http;
using Pipaslot.Mediator.Http.Serialization;
using System.Text.Json;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Compare the mediator contract serializer with plain System.Text.Json for both directions of a call: the request
/// (client serializes the action, server deserializes it) and the response (server serializes, client deserializes).
/// </summary>
/// <remarks>
/// The serializers come from <c>AddMediatorClient</c>/<c>AddMediatorServer</c>, so the credible type checks of the default
/// configuration are part of the measurement. <see cref="ItemCount"/> covers a typical small payload and a large list.
/// </remarks>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory, BenchmarkLogicalGroupRule.ByParams)]
[CategoriesColumn]
public class Serialization
{
    private const string RequestCategory = "Request";
    private const string ResponseCategory = "Response";

    [Params(1, 1000)]
    public int ItemCount { get; set; }

    private SaveDataAction _action = null!;
    private DataResult _result = null!;
    private IContractSerializer _clientSerializer = null!;
    private IContractSerializer _serverSerializer = null!;
    private readonly JsonSerializerOptions _options = new() { PropertyNamingPolicy = null };

    [GlobalSetup]
    public void GlobalSetup()
    {
        var data = Enumerable.Range(1, ItemCount).Select(index => new DataDto
        {
            Prop1 = $"prop1-{index}",
            Prop2 = $"prop2-{index}",
            Prop3 = $"prop3-{index}",
            Prop4 = $"prop4-{index}",
            Prop5 = $"prop5-{index}"
        }).ToList();
        _action = new SaveDataAction(data);
        _result = new DataResult { Data = data };

        var clientServices = new ServiceCollection();
        clientServices.AddMediatorClient(o => o.AddContextAccessor = false).AddActions([typeof(SaveDataAction)]);
        _clientSerializer = clientServices.BuildServiceProvider().GetRequiredService<IContractSerializer>();

        var serverServices = new ServiceCollection();
        serverServices.AddMediatorServer().AddActions([typeof(SaveDataAction)]);
        _serverSerializer = serverServices.BuildServiceProvider().GetRequiredService<IContractSerializer>();

        if (((SaveDataAction)MediatorRequest()).Data.Count != ItemCount || ((IMediatorResponse<DataResult>)MediatorResponse()).Result.Data.Count != ItemCount)
        {
            throw new InvalidOperationException("The mediator serializer does not round trip the benchmark payload.");
        }
    }

    [Benchmark(Baseline = true), BenchmarkCategory(RequestCategory)]
    public object? SystemTextJsonRequest()
    {
        var json = JsonSerializer.Serialize(_action, _options);
        return JsonSerializer.Deserialize<SaveDataAction>(json, _options);
    }

    [Benchmark, BenchmarkCategory(RequestCategory)]
    public object MediatorRequest()
    {
        var request = _clientSerializer.SerializeRequest(_action);
        return _serverSerializer.DeserializeRequest(request.Json, request.Streams);
    }

    [Benchmark(Baseline = true), BenchmarkCategory(ResponseCategory)]
    public object? SystemTextJsonResponse()
    {
        var json = JsonSerializer.Serialize(new FakeResponse { Success = true, Results = [_result] }, _options);
        return JsonSerializer.Deserialize<FakeResponse>(json, _options);
    }

    [Benchmark, BenchmarkCategory(ResponseCategory)]
    public object MediatorResponse()
    {
        var json = _serverSerializer.SerializeResponse(new MediatorResponse(true, [_result]));
        return _clientSerializer.DeserializeResponse<DataResult>(json);
    }

    private class FakeResponse
    {
        public bool Success { get; init; }
        public object[] Results { get; init; } = [];
    }

    private record SaveDataAction(List<DataDto> Data) : IMediatorAction<DataResult>;

    private class DataResult
    {
        public List<DataDto> Data { get; init; } = [];
    }

    private class DataDto
    {
        public string Prop1 { get; init; } = string.Empty;
        public string Prop2 { get; init; } = string.Empty;
        public string Prop3 { get; init; } = string.Empty;
        public string Prop4 { get; init; } = string.Empty;
        public string Prop5 { get; init; } = string.Empty;
    }
}
