using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// The server requires the client header (<c>RequireClientHeader</c>, enabled by default) as CSRF protection. A POST a cross-site page could
/// forge without a CORS preflight (<c>text/plain</c>, <c>multipart/form-data</c>) carries no custom header and must be
/// rejected before the handler runs, while the mediator client keeps working once it sends the header (<c>SendClientHeader</c>).
/// </summary>
public class ClientHeaderProtectionTests
{
    private const string Body = "{\"$type\":\"Pipaslot.Mediator.Http.Tests.E2E.Transport.ClientHeaderProtectionTests+Ping, Pipaslot.Mediator.Http.Tests\"}";

    public ClientHeaderProtectionTests()
    {
        PingHandler.Calls = 0;
    }

    [Fact]
    public async Task Execute_DefaultOptions_MediatorClientSucceeds()
    {
        await using var host = await StartHost(requireHeader: null, sendHeader: null);

        var response = await host.Client.Execute(new Ping());

        Assert.True(response.Success, response.GetErrorMessage());
    }

    [Fact]
    public async Task Post_DefaultOptionsTextPlainWithoutHeader_ReturnsBadRequestWithoutRunningHandler()
    {
        await using var host = await StartHost(requireHeader: null);
        using var http = host.CreateHttpClient();

        var response = await http.PostAsync(MediatorConstants.Endpoint, new StringContent(Body, Encoding.UTF8, "text/plain"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, PingHandler.Calls);
    }

    [Fact]
    public async Task Execute_HeaderRequired_MediatorClientSucceeds()
    {
        await using var host = await StartHost(requireHeader: true);

        var response = await host.Client.Execute(new Ping());

        Assert.True(response.Success, response.GetErrorMessage());
    }

    [Fact]
    public async Task Execute_HeaderRequiredButClientDoesNotSendIt_ClientReceivesFailure()
    {
        await using var host = await StartHost(requireHeader: true, sendHeader: false);

        var response = await host.Client.Execute(new Ping());

        Assert.True(response.Failure);
        Assert.Contains(MediatorConstants.ClientHeaderName, response.GetErrorMessage());
        Assert.Equal(0, PingHandler.Calls);
    }

    [Fact]
    public async Task Post_HeaderRequiredTextPlainWithoutHeader_ReturnsBadRequestWithoutRunningHandler()
    {
        await using var host = await StartHost(requireHeader: true);
        using var http = host.CreateHttpClient();

        var response = await http.PostAsync(MediatorConstants.Endpoint, new StringContent(Body, Encoding.UTF8, "text/plain"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, PingHandler.Calls);
    }

    [Fact]
    public async Task Post_HeaderRequiredMultipartWithoutHeader_ReturnsBadRequestWithoutRunningHandler()
    {
        await using var host = await StartHost(requireHeader: true);
        using var http = host.CreateHttpClient();
        using var form = new MultipartFormDataContent { { new StringContent(Body), "json" } };

        var response = await http.PostAsync(MediatorConstants.Endpoint, form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, PingHandler.Calls);
    }

    [Fact]
    public async Task Post_HeaderNotRequiredTextPlainWithoutHeader_RunsHandler()
    {
        await using var host = await StartHost(requireHeader: false);
        using var http = host.CreateHttpClient();

        var response = await http.PostAsync(MediatorConstants.Endpoint, new StringContent(Body, Encoding.UTF8, "text/plain"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, PingHandler.Calls);
    }

    /// <param name="requireHeader">Server option, null keeps its default</param>
    /// <param name="sendHeader">Client option, null keeps its default</param>
    private static Task<MediatorTestHost> StartHost(bool? requireHeader, bool? sendHeader = true)
    {
        return MediatorTestHost.Start(
            server: s => s.AddActions([typeof(Ping)]).AddHandlers([typeof(PingHandler)]),
            client: c => c.AddActions([typeof(Ping)]),
            serverOptions: o => o.RequireClientHeader = requireHeader ?? o.RequireClientHeader,
            clientOptions: o => o.SendClientHeader = sendHeader ?? o.SendClientHeader);
    }

    private record Ping : IRequest<string>;

    private class PingHandler : IRequestHandler<Ping, string>
    {
        public static int Calls;

        public Task<string> Handle(Ping action, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult("pong");
        }
    }
}
