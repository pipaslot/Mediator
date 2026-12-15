using NSubstitute;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Serialization;
using Pipaslot.Mediator.Http.Serialization.V3;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.Serialization.V3;

/// <summary>
/// The body is read from a stream (<c>DeserializeRequestAsync</c>/<c>DeserializeResponseAsync</c>), as the server does for a
/// JSON POST and the client for every response. The string overloads are covered by the other
/// <c>JsonContractSerializer_*Tests</c>; <see cref="ContractSerializer_DefaultStreamBodyTests"/> covers a custom serializer
/// that only implements them.
/// </summary>
public class JsonContractSerializer_StreamBodyTests : ContractSerializerBaseTest
{
    protected override IContractSerializer CreateSerializer(ICredibleProvider provider)
    {
        var options = Substitute.For<IMediatorOptions>();
        return new JsonContractSerializer(provider, options);
    }

    [Fact]
    public async Task DeserializeRequestAsync_SerializedRequest_RoundTrips()
    {
        var sut = CreateSerializer();
        var serialized = sut.SerializeRequest(new Message("hello", 5));

        var deserialized = await sut.DeserializeRequestAsync(ToStream(serialized.Json), [], CancellationToken.None);

        Assert.Equal(new Message("hello", 5), deserialized);
    }

    [Fact]
    public async Task DeserializeResponseAsync_SerializedResponse_RoundTrips()
    {
        var sut = CreateSerializer();
        var json = sut.SerializeResponse(new MediatorResponse(true, [new Result("hello")]));

        var deserialized = await sut.DeserializeResponseAsync<Result>(ToStream(json), CancellationToken.None);

        Assert.Equal(new Result("hello"), deserialized.Result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{\"secret\":\"not a contract\"")]
    public async Task DeserializeRequestAsync_InvalidBody_ThrowsRequestErrorWithoutEchoingBody(string body)
    {
        var sut = CreateSerializer();

        var exception = await Assert.ThrowsAsync<MediatorHttpException>(() => sut.DeserializeRequestAsync(ToStream(body), [], CancellationToken.None));

        Assert.True(exception.IsRequestError);
        Assert.DoesNotContain("secret", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("<html>Bad gateway</html>")]
    public async Task DeserializeResponseAsync_InvalidBody_ThrowsMediatorHttpException(string body)
    {
        var sut = CreateSerializer();

        await Assert.ThrowsAsync<MediatorHttpException>(() => sut.DeserializeResponseAsync<Result>(ToStream(body), CancellationToken.None));
    }

    [Fact]
    public async Task DeserializeRequestAsync_StreamFailsToRead_PropagatesIOExceptionUnwrapped()
    {
        var sut = CreateSerializer();

        // The host reports e.g. a body over its size limit as an IOException; it must not turn into "invalid contract"
        await Assert.ThrowsAsync<IOException>(() => sut.DeserializeRequestAsync(new FailingStream(), [], CancellationToken.None));
    }

    [Fact]
    public async Task DeserializeRequestAsync_Canceled_ThrowsOperationCanceledException()
    {
        var sut = CreateSerializer();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.DeserializeRequestAsync(ToStream("{}"), [], cts.Token));
    }

    private static MemoryStream ToStream(string body) => new(Encoding.UTF8.GetBytes(body));

    private record Message(string Name, int Number) : IMessage;

    private record Result(string Name);

    private class FailingStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("Request body too large.");

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            throw new IOException("Request body too large.");

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new IOException("Request body too large.");
    }
}
