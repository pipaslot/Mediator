using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// The server limits the request body size (<c>MaxRequestBodySize</c>). A request whose declared length exceeds it is
/// rejected with 413 before the body is read and before any handler runs, so an oversized upload is never buffered.
/// Uploads within the limit are covered by <see cref="MultipartUploadRoundTripTests"/>.
/// </summary>
public class RequestBodyLimitTests
{
    private const long Limit = 1024;

    public RequestBodyLimitTests()
    {
        UploadHandler.Calls = 0;
    }

    [Fact]
    public async Task Execute_UploadOverLimit_ClientReceivesFailureWithoutRunningHandler()
    {
        await using var host = await StartHost(Limit);

        var response = await host.Client.Execute(new Upload(new MemoryStream(new byte[Limit * 2])));

        Assert.True(response.Failure);
        Assert.Contains(Limit.ToString(), response.GetErrorMessage());
        Assert.Equal(0, UploadHandler.Calls);
    }

    [Fact]
    public async Task Execute_UploadWithinLimit_HandlerReceivesContent()
    {
        await using var host = await StartHost(Limit);

        var response = await host.Client.Execute(new Upload(new MemoryStream(new byte[Limit / 4])));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(Limit / 4, response.Result);
    }

    [Fact]
    public async Task Execute_NoLimitConfigured_LargeUploadSucceeds()
    {
        await using var host = await StartHost(null);

        var response = await host.Client.Execute(new Upload(new MemoryStream(new byte[Limit * 2])));

        Assert.True(response.Success, response.GetErrorMessage());
        Assert.Equal(Limit * 2, response.Result);
    }

    [Fact]
    public async Task Post_JsonBodyOverLimit_ReturnsPayloadTooLarge()
    {
        await using var host = await StartHost(Limit);
        using var http = host.CreateHttpClient();
        var body = "{\"$type\":\"x\",\"Padding\":\"" + new string('a', (int)Limit) + "\"}";

        var response = await http.PostAsync(MediatorConstants.Endpoint, new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    private static Task<MediatorTestHost> StartHost(long? limit)
    {
        return MediatorTestHost.Start(
            server: s => s.AddActions([typeof(Upload)]).AddHandlers([typeof(UploadHandler)]),
            client: c => c.AddActions([typeof(Upload)]),
            serverOptions: o => o.MaxRequestBodySize = limit);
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
}
