using BenchmarkDotNet.Attributes;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Serialization.V3;
using System.Text;

namespace Pipaslot.Mediator.Benchmarks;

/// <summary>
/// Server-side deserialization of a JSON POST body, including reading it: first into a string, or straight from the stream.
/// </summary>
[MemoryDiagnoser]
public class RequestBodyReading
{
    private JsonContractSerializer _serializer = null!;
    private byte[] _body = null!;

    [Params(1, 1000)]
    public int Items;

    [GlobalSetup]
    public void GlobalSetup()
    {
        _serializer = new JsonContractSerializer(new FakeProvider(), new ServerMediatorOptions());
        var action = new Action { Items = Enumerable.Range(0, Items).Select(i => $"item-{i}-abcdefghijklmnopqrstuvwxyz").ToList() };
        _body = Encoding.UTF8.GetBytes(_serializer.SerializeRequest(action).Json);
    }

    [Benchmark(Baseline = true)]
    public async Task<object> ReadAsString()
    {
        using var reader = new StreamReader(new MemoryStream(_body), Encoding.UTF8);
        var body = await reader.ReadToEndAsync();
        return _serializer.DeserializeRequest(body, []);
    }

    [Benchmark]
    public async Task<object> ReadAsStream() => await _serializer.DeserializeRequestAsync(new MemoryStream(_body), [], CancellationToken.None);

    public class Action : IMediatorAction<string>
    {
        public List<string> Items { get; set; } = [];
    }

    private class FakeProvider : ICredibleProvider
    {
        public void VerifyCredibility(Type type)
        {
        }
    }
}
