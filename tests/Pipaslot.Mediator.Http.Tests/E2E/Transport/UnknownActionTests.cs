using Pipaslot.Mediator.Http.Tests.E2E.Fixtures;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Tests.E2E.Transport;

/// <summary>
/// The server receives an action it does not accept: either a type name that does not exist in the server process at all
/// (e.g. a stale WASM client after a deploy), or a type that exists but is not registered on the server. An unknown type
/// is rejected while reading the request; a known but unregistered action from a trusted assembly passes deserialization
/// and fails in the pipeline for lack of a handler. Differs from <see cref="UnhandledServerFailureTests"/>, where the
/// action is registered and its handler fails.
/// </summary>
public class UnknownActionTests
{
    [Fact]
    public async Task Post_TypeUnknownToServer_ReturnsBadRequestNamingTheType()
    {
        await using var host = await StartHost();
        using var http = host.CreateHttpClient();
        http.DefaultRequestHeaders.Add(MediatorConstants.ClientHeaderName, "1");
        using var content = new StringContent("{\"$type\":\"Missing.Namespace.RemovedAction, Missing.Assembly\"}", Encoding.UTF8, "application/json");

        var response = await http.PostAsync(MediatorConstants.Endpoint, content);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("{\"Success\":false", body);
        Assert.Contains("Can not recognize type Missing.Namespace.RemovedAction", body);
    }

    [Fact]
    public async Task Execute_ActionNotRegisteredOnServer_ClientReceivesGenericFailure()
    {
        await using var host = await StartHost();

        var response = await host.Client.Execute(new ClientOnlyRequest());

        Assert.True(response.Failure);
        Assert.Equal(Mediator.GenericErrorMessage, response.GetErrorMessage());
    }

    private static Task<MediatorTestHost> StartHost()
    {
        return MediatorTestHost.Start(
            server: s => s.AddActions([typeof(KnownRequest)]).AddHandlers([typeof(KnownRequestHandler)]),
            client: c => c.AddActions([typeof(KnownRequest), typeof(ClientOnlyRequest)]));
    }

    private record KnownRequest : IRequest<string>;

    private record ClientOnlyRequest : IRequest<string>;

    private class KnownRequestHandler : IRequestHandler<KnownRequest, string>
    {
        public Task<string> Handle(KnownRequest action, CancellationToken cancellationToken) => Task.FromResult("ok");
    }
}
