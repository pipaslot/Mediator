using Demo.Contracts;
using Demo.Server.Tests.Fixtures;
using Pipaslot.Mediator.Http;
using System.Net;
using System.Text;

namespace Demo.Server.Tests.E2E.Endpoint;

/// <summary>
/// A POST to the mediator endpoint without the mediator client header, as a cross-site form or a <c>text/plain</c> fetch
/// sends it. The Demo requires the header, so the request is rejected before its body is read, even with a valid cookie.
/// Calls through the mediator client, which sends the header, are covered by the other E2E tests.
/// </summary>
public class ClientHeaderProtectionTests(DemoTestHost host) : IClassFixture<DemoTestHost>
{
    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/json")]
    public async Task Post_SignedInWithoutClientHeader_ReturnsBadRequest(string contentType)
    {
        using var http = host.CreateHttpClient(Users.Customer);
        var content = new StringContent("{}", Encoding.UTF8, contentType);

        var response = await http.PostAsync("/" + Constants.CustomMediatorUrl.TrimStart('/'), content);

        // The message tells it apart from a 400 for a malformed body
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(MediatorConstants.ClientHeaderName, await response.Content.ReadAsStringAsync());
    }
}
