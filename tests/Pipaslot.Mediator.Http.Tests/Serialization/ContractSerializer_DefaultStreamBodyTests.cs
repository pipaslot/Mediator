using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Http.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.Serialization;

/// <summary>
/// A custom <see cref="IContractSerializer"/> implements only the string overloads, so the stream overloads fall back to the
/// interface's default implementation. <see cref="V3.JsonContractSerializer_StreamBodyTests"/> covers the built-in serializer,
/// which overrides them.
/// </summary>
public class ContractSerializer_DefaultStreamBodyTests
{
    [Fact]
    public async Task DeserializeRequestAsync_CustomSerializer_PassesWholeBodyToStringOverload()
    {
        var custom = new StringOnlySerializer();
        IContractSerializer sut = custom;

        await sut.DeserializeRequestAsync(ToStream("{\"body\":1}"), [], CancellationToken.None);

        Assert.Equal("{\"body\":1}", custom.ReceivedBody);
    }

    [Fact]
    public async Task DeserializeResponseAsync_CustomSerializer_PassesWholeBodyToStringOverload()
    {
        var custom = new StringOnlySerializer();
        IContractSerializer sut = custom;

        await sut.DeserializeResponseAsync<string>(ToStream("{\"body\":2}"), CancellationToken.None);

        Assert.Equal("{\"body\":2}", custom.ReceivedBody);
    }

    [Fact]
    public async Task DeserializeRequestAsync_CustomSerializerEmptyBody_ThrowsRequestErrorWithoutCallingStringOverload()
    {
        var custom = new StringOnlySerializer();
        IContractSerializer sut = custom;

        var exception = await Assert.ThrowsAsync<MediatorHttpException>(() => sut.DeserializeRequestAsync(ToStream(" "), [], CancellationToken.None));

        Assert.True(exception.IsRequestError);
        Assert.Null(custom.ReceivedBody);
    }

    private static MemoryStream ToStream(string body) => new(Encoding.UTF8.GetBytes(body));

    private class StringOnlySerializer : IContractSerializer
    {
        public string? ReceivedBody { get; private set; }

        public SerializedRequest SerializeRequest(IMediatorAction request) => throw new NotSupportedException();

        public IMediatorAction DeserializeRequest(string requestBody, ICollection<StreamContract> streams)
        {
            ReceivedBody = requestBody;
            return new Message();
        }

        public string SerializeResponse(IMediatorResponse response) => throw new NotSupportedException();

        public IMediatorResponse<TResult> DeserializeResponse<TResult>(string response)
        {
            ReceivedBody = response;
            return new MediatorResponse<TResult>(true, []);
        }
    }

    private class Message : IMessage;
}
