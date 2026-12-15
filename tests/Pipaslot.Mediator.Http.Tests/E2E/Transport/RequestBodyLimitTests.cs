using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// The server host (Kestrel, IIS) refuses to read a request body over its own <c>MaxRequestBodySize</c>. TestServer has no
/// such limit, so a middleware in front of the mediator endpoint simulates the host: it reports the limit through
/// <see cref="IHttpMaxRequestBodySizeFeature"/> and throws the host's <see cref="BadHttpRequestException"/> once the body
/// grows past it. Uploads within the limit are covered by <see cref="MultipartUploadRoundTripTests"/>.
/// </summary>
public class RequestBodyLimitTests
{
    private const long Limit = 1024;

    public RequestBodyLimitTests()
    {
        UploadHandler.Calls = 0;
    }

    [Fact]
    public async Task Execute_UploadOverServerLimit_ClientReceivesFailureNamingLimit()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new Upload(new MemoryStream(new byte[Limit * 2])));

        Assert.True(response.Failure);
        Assert.Contains(Limit.ToString(), response.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_UploadOverServerLimit_HandlerIsNotCalled()
    {
        await using var host = await StartHost();

        await host.Client.Execute(new Upload(new MemoryStream(new byte[Limit * 2])));

        Assert.Equal(0, UploadHandler.Calls);
    }

    [Fact]
    public async Task Post_JsonBodyOverServerLimit_ReturnsPayloadTooLarge()
    {
        await using var host = await StartHost();
        using var http = host.CreateHttpClient();
        http.DefaultRequestHeaders.Add(MediatorConstants.ClientHeaderName, "1");
        var body = "{\"$type\":\"x\",\"Padding\":\"" + new string('a', (int)Limit) + "\"}";

        var response = await http.PostAsync(MediatorConstants.Endpoint, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s.AddActions([typeof(Upload)]).AddHandlers([typeof(UploadHandler)]),
            client: c => c.AddActions([typeof(Upload)]),
            serverPipeline: app => app.Use((context, next) =>
            {
                context.Features.Set<IHttpMaxRequestBodySizeFeature>(new SizeFeature());
                context.Request.Body = new LimitedStream(context.Request.Body);
                return next(context);
            }));
    }

    private record Upload(Stream Content) : IRequest<long>;

    private class UploadHandler : IRequestHandler<Upload, long>
    {
        public static int Calls;

        public async Task<long> Handle(Upload action, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            using var buffer = new MemoryStream();
            await action.Content.CopyToAsync(buffer, cancellationToken);
            return buffer.Length;
        }
    }

    private class SizeFeature : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly => true;

        public long? MaxRequestBodySize
        {
            get => Limit;
            set => throw new InvalidOperationException();
        }
    }

    /// <summary>Reads like the host does: fails with 413 once more than <see cref="Limit"/> bytes were read.</summary>
    private class LimitedStream(Stream inner) : Stream
    {
        private long _read;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _read; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => Count(await inner.ReadAsync(buffer, cancellationToken));

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => Count(await inner.ReadAsync(buffer.AsMemory(offset, count), cancellationToken));

        private int Count(int read)
        {
            _read += read;
            if (_read > Limit)
            {
                throw new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge);
            }

            return read;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
