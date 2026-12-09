namespace Pipaslot.Mediator.Http.Configuration;

/// <summary>
/// Options of the client side of the HTTP transport, passed to
/// <see cref="ServiceCollectionExtensions.AddMediatorClient(Microsoft.Extensions.DependencyInjection.IServiceCollection, System.Action{ClientMediatorOptions})"/>.
/// </summary>
/// <remarks>
/// The client sends actions to the server and deserializes the results it gets back, so the credible-type allowlist
/// configured here applies to result types (see <see cref="BaseMediatorOptions{TBuilder}.DeserializeOnlyCredibleResultTypes"/>).
/// The server counterpart is <see cref="ServerMediatorOptions"/>.
/// </remarks>
public class ClientMediatorOptions : BaseMediatorOptions<ClientMediatorOptions>
{
    /// <inheritdoc/>
    public override bool AddContextAccessor { get; set; } = false;

    /// <summary>
    /// Send the <see cref="MediatorConstants.ClientHeaderName"/> header with every request. Disabled by default.
    /// </summary>
    /// <remarks>
    /// Enable it together with <see cref="ServerMediatorOptions.RequireClientHeader"/> on the server, which rejects requests
    /// without the header as CSRF protection. When the client runs on a different origin than the server, the server's CORS
    /// policy has to allow the header (<c>WithHeaders(MediatorConstants.ClientHeaderName)</c> or <c>AllowAnyHeader()</c>),
    /// otherwise the browser's preflight blocks every mediator call.
    /// </remarks>
    public bool SendClientHeader { get; set; }
}