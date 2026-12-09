using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Configuration;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http;

/// <summary>
/// ASP.NET Core middleware that serves the mediator endpoint: it deserializes the incoming action, dispatches it through
/// <see cref="IMediator"/> and writes the serialized <see cref="IMediatorResponse"/> back.
/// </summary>
/// <remarks>
/// Register it with <see cref="ApplicationBuilderExtensions.UseMediator(Microsoft.AspNetCore.Builder.IApplicationBuilder, bool, bool)"/>
/// instead of constructing it. Only POST (and GET, restricted by <see cref="ServerMediatorOptions.HttpGetConditions"/>) requests to
/// <see cref="BaseMediatorOptions{TBuilder}.Endpoint"/> are handled; everything else goes to the next middleware. It marks the request
/// as a public API call, which <see cref="Middlewares.DirectHttpCallProtectionMiddleware"/> and
/// <c>UseWhenDirectHttpCall</c> rely on. The response status follows, in order: an <see cref="IMediatorHttpResult"/> in the
/// results (which writes the response itself), a hint set by <see cref="MediatorContextExtensions.SetResponseStatusCodeHint"/>,
/// <see cref="ServerMediatorOptions.ErrorHttpStatusCode"/> for a failed result.
/// </remarks>
/// <param name="next">Next middleware of the ASP.NET Core pipeline.</param>
/// <param name="option">Server options.</param>
/// <param name="serializer">Serializer of the wire contract.</param>
/// <param name="configurator">Mediator configuration, used to resolve the result type of an incoming action.</param>
public class MediatorMiddleware(RequestDelegate next, ServerMediatorOptions option, IContractSerializer serializer, MediatorConfigurator configurator)
{
    /// <summary>
    /// Handles the request when it targets the mediator endpoint, otherwise delegates to the next middleware.
    /// </summary>
    /// <param name="context">HTTP context of the current request.</param>
    /// <exception cref="MediatorHttpException">The results contain more than one <see cref="IMediatorHttpResult"/>.</exception>
    public async Task Invoke(HttpContext context)
    {
        context.MarkAsMediatorPublicApiRequest();

        var method = context.Request.Method;
        var isPost = HttpMethods.IsPost(method);
        var isGet = HttpMethods.IsGet(method);
        if (context.Request.Path == option.Endpoint && (isPost || isGet))
        {
            var mediatorResponse = await SafeExecute(context, isPost).ConfigureAwait(false);

            var httpResults = mediatorResponse.Results.OfType<IMediatorHttpResult>().ToList();
            if (httpResults.Count > 1)
            {
                throw MediatorHttpException.CreateForMultipleHttpResults(httpResults.Count);
            }

            if (httpResults.Count == 1)
            {
                await httpResults[0].ApplyAsync(context, context.RequestAborted).ConfigureAwait(false);
                return;
            }

            // A later hint overrides an earlier one, same as MediatorContext.Features.Set would.
            var statusCodeHint = mediatorResponse.Results.OfType<ResponseStatusCodeHint>().LastOrDefault();
            if (statusCodeHint is not null && !context.Response.HasStarted)
            {
                context.Response.StatusCode = statusCodeHint.StatusCode;
            }
            // Change status code only if has default value (200: OK)
            else if (context.Response.StatusCode == (int)HttpStatusCode.OK && mediatorResponse.Failure)
            {
                context.Response.StatusCode = option.ErrorHttpStatusCode;
            }

            if (!context.Response.HasStarted)
            {
                // The hint is an internal signal for the status code only - never part of the serialized JSON body.
                var bodyResponse = statusCodeHint is null
                    ? mediatorResponse
                    : new MediatorResponse(mediatorResponse.Success, mediatorResponse.Results.Where(r => r is not ResponseStatusCodeHint));
                var serializedResponse = serializer.SerializeResponse(bodyResponse);
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsync(serializedResponse).ConfigureAwait(false);
            }
        }
        else
        {
            await next(context).ConfigureAwait(false);
        }
    }

    private async Task<IMediatorResponse> SafeExecute(HttpContext context, bool isPost)
    {
        try
        {
            // Checked before the body is read, so a forged cross-site request costs no deserialization
            if (isPost && option.RequireClientHeader && !context.Request.Headers.ContainsKey(MediatorConstants.ClientHeaderName))
            {
                throw MediatorHttpException.CreateForMissingClientHeader();
            }

            IMediatorAction action;
            var mediator = CreateMediator(context);
            if (!context.Request.HasFormContentType)
            {
                // Standard JSON expected body or HTTP GET
                //TODO: read body as stream
                var body = isPost
                    ? await GetBody(context).ConfigureAwait(false)
                    : context.Request.Query.TryGetValue(MediatorConstants.ActionQueryParamName, out var actionQuery)
                        ? actionQuery.ToString()
                        : "";
                if (string.IsNullOrWhiteSpace(body))
                {
                    throw MediatorHttpException.CreateForInvalidRequest(body);
                }
                action = serializer.DeserializeRequest(body, []);
            }
            else
            {
                // body was sent as Multipart form-data
                var form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);

                // Get json metadata
                var jsonPart = form[MediatorConstants.MultipartFormDataJson].ToString();
                var streams = new List<StreamContract>(form.Files.Count);
                foreach (var file in form.Files)
                {
                    streams.Add(new StreamContract(file.FileName, file.OpenReadStream()));
                }

                action = serializer.DeserializeRequest(jsonPart, streams);
            }

            if (!isPost && !option.HttpGetConditions.IsAllowed(action))
            {
                throw MediatorHttpException.CreateForActionNotAllowedOverHttpGet(action.GetType());
            }

            var mediatorResponse = action is IMediatorActionProvidingData req
                ? await ExecuteRequest(mediator, req, context.RequestAborted).ConfigureAwait(false)
                : await mediator.Dispatch(action, context.RequestAborted).ConfigureAwait(false);
            return mediatorResponse;
        }
        catch (MediatorHttpException ex)
        {
            // Transport error authored by the library, naming the cause (invalid contract, untrusted type, GET not allowed)
            return CreateTransportErrorResponse(ex);
        }
        catch (Exception ex) when (IsRequestBodyTooLarge(ex))
        {
            // The server limit, not the mediator, rejected the body; name it so the cause is found without reading server logs
            var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>()?.MaxRequestBodySize;
            var logger = context.RequestServices.GetService(typeof(ILogger<MediatorMiddleware>)) as ILogger;
            logger?.LogWarning(ex, "Mediator endpoint rejected a request body larger than the server limit of {Limit} bytes.", limit);
            return CreateTransportErrorResponse(MediatorHttpException.CreateForRequestBodyTooLarge(limit));
        }
        catch (Exception ex)
        {
            // Anything else (form reader failure, configuration error) may carry internal detail: the full exception goes
            // to the log only, the client gets a generic message.
            var logger = context.RequestServices.GetService(typeof(ILogger<MediatorMiddleware>)) as ILogger;
            logger?.LogError(ex, "Mediator endpoint failed to process the request.");
            return new MediatorResponse(Mediator.GenericErrorMessage);
        }
    }

    /// <summary>
    /// Recognizes the server (Kestrel, IIS in-process) refusing to read a body over its <c>MaxRequestBodySize</c>. The
    /// exception type ships with the ASP.NET Core shared framework, which this package does not reference, so it is matched
    /// by name and its status code read via reflection - only on the failure path.
    /// </summary>
    private static bool IsRequestBodyTooLarge(Exception ex)
    {
        for (var current = ex; current is not null; current = current.InnerException)
        {
            if (current is IOException
                && current.GetType().Name == "BadHttpRequestException"
                && current.GetType().GetProperty("StatusCode")?.GetValue(current) is int statusCode)
            {
                return statusCode == (int)System.Net.HttpStatusCode.RequestEntityTooLarge;
            }
        }

        return false;
    }

    private MediatorResponse CreateTransportErrorResponse(MediatorHttpException ex)
    {
        var response = new MediatorResponse(ex.Message);
        // A faulty request is the caller's error, reported with its own status code rather than as a server failure
        return ex.IsRequestError
            ? new MediatorResponse(false, [..response.Results, new ResponseStatusCodeHint(ex.StatusCode ?? option.BadRequestHttpStatusCode)])
            : response;
    }

    private static IMediator CreateMediator(HttpContext context)
    {
        if (context.RequestServices.GetService(typeof(IMediator)) is not IMediator resolved)
        {
            throw MediatorHttpException.CreateForUnregisteredService(typeof(IMediator));
        }

        return resolved;
    }

    private static async Task<string> GetBody(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
        return await reader.ReadToEndAsync().ConfigureAwait(false);
    }

    private async Task<IMediatorResponse> ExecuteRequest(IMediator mediator, object query, CancellationToken cancellationToken)
    {
        var resultType = configurator.ReflectionCache.GetRequestResultType(query.GetType())
                         ?? throw new MediatorHttpException($"Object {query.GetType()} is not assignable to type {typeof(IMediatorAction<>)}");
        var method = mediator.GetType()
            .GetMethod(nameof(IMediator.Execute))!
            .MakeGenericMethod(resultType);
        try
        {
            var task = (Task)method.Invoke(mediator, [query, cancellationToken])!;
            await task.ConfigureAwait(false);

            var resultProperty = task.GetType().GetProperty("Result");
            var result = resultProperty?.GetValue(task);
            if (result is MediatorResponse mediatorResponse)
            {
                return mediatorResponse;
            }

            return new MediatorResponse(
                $"Unexpected result type from mediator pipeline. Was expected {typeof(MediatorResponse)} but {result?.GetType()} was returned instead.");
        }
        catch (Exception e)
        {
            // This should never happen because mediator handles errors internally. But need to prevent errors if somebody will override mediator behavior
            return new MediatorResponse(e.Message);
        }
    }
}