using BenchmarkDotNet.Attributes;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Serialization.V3;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Serialization of an action on the client and its deserialization on the server, the request half of the contract that
/// <see cref="Serialization"/> does not measure.
/// </summary>
[MemoryDiagnoser]
public class RequestSerialization
{
    private JsonContractSerializer _serializer = null!;
    private string _json = null!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _serializer = new JsonContractSerializer(new FakeProvider(), new ServerMediatorOptions());
        _json = _serializer.SerializeRequest(CreateAction()).Json;
    }

    [Benchmark]
    public object SerializeRequest() => _serializer.SerializeRequest(CreateAction());

    [Benchmark]
    public object DeserializeRequest() => _serializer.DeserializeRequest(_json, []);

    private static Action CreateAction() => new() { Name = "abc", Count = 5 };

    public class Action : IMediatorAction<string>
    {
        public string Name { get; set; } = "";
        public int Count { get; set; }
    }

    private class FakeProvider : ICredibleProvider
    {
        public void VerifyCredibility(Type type)
        {
        }
    }
}
