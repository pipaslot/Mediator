using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Configuration;
using System;

namespace Pipaslot.Mediator.Http;

/// <summary>
/// Thrown (or reported in the mediator response) when the HTTP transport cannot process a request or response, e.g. an
/// unreadable payload, a type rejected by <see cref="Configuration.ICredibleProvider"/>, or an action invoked over HTTP GET that
/// <see cref="Configuration.ServerMediatorOptions.HttpGetConditions"/> does not allow.
/// </summary>
/// <remarks>
/// The message names the cause and, for the rejected-type and GET-allowlist cases, the registration that fixes it.
/// Not related to <see cref="MediatorException"/>, which covers misconfiguration of the in-process mediator.
/// </remarks>
/// <param name="message">Description of the transport failure.</param>
/// <param name="innerException">Underlying exception, e.g. the JSON parsing error.</param>
public class MediatorHttpException(string message, Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>
    /// The request itself is at fault (unreadable contract, unknown or untrusted action type, GET not allowed), as opposed
    /// to a server misconfiguration. The server answers such failures with
    /// <see cref="Configuration.ServerMediatorOptions.BadRequestHttpStatusCode"/>.
    /// </summary>
    internal bool IsRequestError { get; private init; }

    /// <summary>
    /// Status code answering this failure, overriding <see cref="Configuration.ServerMediatorOptions.BadRequestHttpStatusCode"/>.
    /// </summary>
    internal int? StatusCode { get; private init; }

    // The body is not echoed: it can be large, and a reflected request body ends up in the response and in the logs
    internal static MediatorHttpException CreateForInvalidRequest(Exception? innerException = null)
    {
        return new MediatorHttpException("Request body is not a valid JSON contract expected by the mediator.", innerException) { IsRequestError = true };
    }

    internal static MediatorHttpException CreateForInvalidResponse(Exception? innerException = null)
    {
        return new MediatorHttpException("Response body is not a valid JSON contract expected by the mediator.", innerException);
    }

    internal static MediatorHttpException CreateForUnregisteredService(Type serviceType)
    {
        return new MediatorHttpException($"Service {serviceType.FullName} was not registered in service collection.");
    }

    internal static MediatorHttpException CreateForUnrecognizedType(string objectName)
    {
        return new MediatorHttpException(
            $"Can not recognize type {objectName}. The client and the server may be running different versions of the shared contracts, e.g. a cached client after a deployment.") { IsRequestError = true };
    }

    internal static MediatorHttpException CreateForUnregisteredActionType(Type queryType)
    {
        return new MediatorHttpException(
            $"Received action type {queryType.FullName} does not belongs into trusted Marker Assemblies registered in mediator configuration via {nameof(IMediatorConfigurator.AddActionsFromAssembly)} or {nameof(IMediatorConfigurator.AddActionsFromAssemblyOf)}.") { IsRequestError = true };
    }

    internal static MediatorHttpException CreateForUnregisteredResultType(Type resultType)
    {
        return new MediatorHttpException(
            $"Received result type {resultType.FullName} does not belongs into trusted Action results registered in mediator configuration via {nameof(IMediatorConfigurator.AddActionsFromAssembly)} or {nameof(IMediatorConfigurator.AddActionsFromAssemblyOf)} or .AddMediatorClient(o => o.CredibleResultTypes = new Type[]{{...}}).");
    }

    internal static MediatorHttpException CreateForNonContractType(Type queryType)
    {
        return new MediatorHttpException(
            $"Received contract type {queryType.FullName} does not implements interface {nameof(IMediatorAction)} and is not specified in CredibleResultAssemblies neither CredibleResultTypes.") { IsRequestError = true };
    }

    internal static MediatorHttpException CreateForNotConstructableJsonConverter()
    {
        return new MediatorHttpException("Can not activate JsonConverter class");
    }

    internal static MediatorHttpException CreateForMultipleHttpResults(int count)
    {
        return new MediatorHttpException(
            $"Root action Results contain {count} objects implementing {nameof(IMediatorHttpResult)}, but at most one is allowed. " +
            $"Only one handler in the call chain may forward a {nameof(IMediatorHttpResult)} as its own result.");
    }

    internal static MediatorHttpException CreateForMissingClientHeader()
    {
        return new MediatorHttpException(
            $"The request does not carry the {MediatorConstants.ClientHeaderName} header required by the server. Keep ClientMediatorOptions.SendClientHeader enabled in AddMediatorClient.")
        {
            IsRequestError = true
        };
    }

    internal static MediatorHttpException CreateForRequestBodyTooLarge(long? limit)
    {
        var limitText = limit is null ? "the limit" : $"the limit of {limit} bytes";
        return new MediatorHttpException(
            $"The request body exceeds {limitText} accepted by the server. Raise MaxRequestBodySize of the server (Kestrel or IIS) to accept larger uploads.")
        {
            IsRequestError = true,
            StatusCode = (int)System.Net.HttpStatusCode.RequestEntityTooLarge
        };
    }

    internal static MediatorHttpException CreateForActionNotAllowedOverHttpGet(Type actionType)
    {
        return new MediatorHttpException(
            $"Action {actionType.FullName} is not allowed to be invoked over HTTP GET. Allow it via " +
            $"{nameof(Configuration.ServerMediatorOptions.HttpGetConditions)}.{nameof(Configuration.HttpGetActionAllowlist.Allow)} only if it is safe to trigger " +
            "from a plain hyperlink or embedded resource (GET requests can be triggered cross-site without the caller's consent).") { IsRequestError = true };
    }
}