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
    /// <summary>
    /// Register <see cref="IMediatorContextAccessor"/> and <see cref="Pipaslot.Mediator.Notifications.INotificationProvider"/>. Disabled by default on the
    /// client: its actions run on the server, so a client call is not nested and needs no tracking.
    /// </summary>
    /// <remarks>
    /// Enable it when the client runs handlers locally (<c>UseHandlerExecution</c>) that call the mediator again, or when
    /// it needs <see cref="IMediatorFacade"/> or the context outside of a middleware. Without it every call is a root call
    /// (<see cref="Pipaslot.Mediator.Middlewares.MediatorContext.IsNested"/> is always false).
    /// </remarks>
    public override bool AddContextAccessor { get; set; } = false;

    /// <summary>
    /// Send the <see cref="MediatorConstants.ClientHeaderName"/> header with every request. Enabled by default.
    /// </summary>
    /// <remarks>
    /// Required by <see cref="ServerMediatorOptions.RequireClientHeader"/> on the server (enabled by default), which rejects
    /// requests without the header as CSRF protection. When the client runs on a different origin than the server, the server's CORS
    /// policy has to allow the header (<c>WithHeaders(MediatorConstants.ClientHeaderName)</c> or <c>AllowAnyHeader()</c>),
    /// otherwise the browser's preflight blocks every mediator call.
    /// </remarks>
    public bool SendClientHeader { get; set; } = true;
}