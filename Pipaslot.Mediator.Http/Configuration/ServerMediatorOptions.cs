namespace Pipaslot.Mediator.Http.Configuration;

/// <summary>
/// Options of the server side of the HTTP transport, passed to
/// <see cref="ServiceCollectionExtensions.AddMediatorServer(Microsoft.Extensions.DependencyInjection.IServiceCollection, System.Action{ServerMediatorOptions})"/>.
/// </summary>
/// <remarks>
/// The server deserializes actions that arrive from outside the trust boundary, so it keeps the credible-type allowlist
/// enabled by default (<see cref="DeserializeOnlyCredibleActionTypes"/>) and lets an action run over HTTP GET only when
/// <see cref="HttpGetConditions"/> allows it. The client counterpart is <see cref="ClientMediatorOptions"/>.
/// </remarks>
public class ServerMediatorOptions : BaseMediatorOptions<ServerMediatorOptions>
{
    /// <summary>
    /// Protect deserialization process by check whether target type is credible.
    /// Prevents agains exploiting this feature by attackers. Enabled by default.
    /// </summary>
    /// <remarks>
    /// While enabled, two conditions must both hold for every type created from an incoming payload. First, when any
    /// action assembly was registered through <c>AddActionsFromAssemblyOf&lt;T&gt;</c> on the configurator, the type must
    /// belong to one of those assemblies. Second, the type must be an action, or be added via
    /// <see cref="BaseMediatorOptions{TBuilder}.AddCredibleResultType{T}"/> or
    /// <see cref="BaseMediatorOptions{TBuilder}.AddCredibleResultAssemblyOf{T}"/> (also as an item of a collection).
    /// The credible additions therefore do not widen the first condition: a contract type from another assembly needs
    /// that assembly registered as an action assembly too. A rejected request fails with
    /// <see cref="MediatorHttpException"/>; fix that by registering the missing assembly or type. Turning the
    /// flag off removes the check, so a caller can name any type for the server to instantiate while deserializing
    /// - an exposure to deserialization attacks, not a fix for a rejected action.
    /// </remarks>
    public bool DeserializeOnlyCredibleActionTypes { get; set; } = true;

    /// <summary>
    /// HTTP Status code returned in server response when mediator returns any error
    /// </summary>
    /// <remarks>
    /// Applied only while the response status is still 200; a status code set through
    /// <see cref="MediatorContextExtensions.SetResponseStatusCodeHint"/> takes precedence. Defaults to
    /// <see cref="MediatorConstants.ErrorHttpStatusCode"/>.
    /// </remarks>
    public int ErrorHttpStatusCode { get; set; } = MediatorConstants.ErrorHttpStatusCode;

    /// <summary>
    /// HTTP status code returned when the request itself is invalid and is rejected before the pipeline runs: an
    /// unreadable contract, an unknown or non-credible action type, or an action not allowed over HTTP GET.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="MediatorConstants.BadRequestHttpStatusCode"/> (400), so monitoring does not count a faulty or
    /// outdated client as a server failure. A failure inside the pipeline (handler, middleware, authorization) uses
    /// <see cref="ErrorHttpStatusCode"/> instead. <c>AddMediatorClient</c> reads the failure from the response body and does
    /// not depend on either status code.
    /// </remarks>
    public int BadRequestHttpStatusCode { get; set; } = MediatorConstants.BadRequestHttpStatusCode;

    /// <summary>
    /// Reject every POST to <see cref="BaseMediatorOptions{TBuilder}.Endpoint"/> that does not carry the
    /// <see cref="MediatorConstants.ClientHeaderName"/> header, with <see cref="BadRequestHttpStatusCode"/>. Disabled by default.
    /// </summary>
    /// <remarks>
    /// CSRF protection for cookie-authenticated apps. The endpoint reads the action from any POST body, including
    /// <c>text/plain</c> and <c>multipart/form-data</c>, which a malicious page can submit cross-site without a CORS preflight,
    /// and <c>SameSite=Lax</c> cookies do not stop such a request from a sibling subdomain. A custom header cannot be added
    /// cross-site without a preflight, so requiring it closes that gap. Enable
    /// <see cref="ClientMediatorOptions.SendClientHeader"/> in <c>AddMediatorClient</c> first; any other caller of the endpoint
    /// (scripts, tests, other services) has to add the header too.
    /// HTTP GET requests are not checked: they come from plain links, cannot carry the header, and only actions allowed by
    /// <see cref="HttpGetConditions"/> run over GET.
    /// </remarks>
    public bool RequireClientHeader { get; set; }

    /// <summary>
    /// Maximum size in bytes of a request body accepted by the mediator endpoint, including all uploaded files of a
    /// multipart request. <c>null</c> (default) leaves the limit to the server (Kestrel/IIS, 30 MB by default).
    /// </summary>
    /// <remarks>
    /// Enforced before the body is read, so an oversized upload is not buffered (multipart files spill to disk) before a
    /// handler can reject it: a request whose <c>Content-Length</c> exceeds the limit gets 413 Payload Too Large without the
    /// pipeline running. For a body without <c>Content-Length</c> (chunked), the limit is handed to the server through
    /// <c>IHttpMaxRequestBodySizeFeature</c>, which aborts reading once it is exceeded; that failure is logged and the client
    /// gets the generic error. Prefer this over raising the server-wide limit only for the mediator endpoint, and keep
    /// per-action size rules (e.g. a 5 MB attachment) in handlers or validators.
    /// </remarks>
    public long? MaxRequestBodySize { get; set; }

    #region HTTP GET allowlist

    /// <summary>
    /// The HTTP GET allowlist: register conditions via <see cref="HttpGetActionAllowlist.Allow"/> deciding whether a
    /// given action instance may be invoked over HTTP GET; when multiple conditions are registered, an action is
    /// allowed if at least one of them returns true. Empty by default, which keeps every action registered with the
    /// mediator invocable over GET (backward compatible). Call <see cref="HttpGetActionAllowlist.Clear"/> to remove
    /// all previously registered conditions and restore that unrestricted default - e.g. when a later configuration
    /// step wants to correct or narrow conditions registered by an earlier one.
    /// </summary>
    public HttpGetActionAllowlist HttpGetConditions { get; } = new();

    #endregion
}
