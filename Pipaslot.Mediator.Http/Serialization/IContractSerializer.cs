using Pipaslot.Mediator.Abstractions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Serialization;

/// <summary>
/// Converts actions and responses to and from the wire contract exchanged between the client and the server.
/// </summary>
/// <remarks>
/// Decides only the shape of the payload; which types the deserializer may create is a separate decision made by
/// <see cref="Configuration.ICredibleProvider"/>, so a custom serializer must call it before instantiating a type named by the
/// payload. The client and the server must use the same wire format. The default implementation is registered by
/// <c>AddMediatorClient</c> and <c>AddMediatorServer</c>.
/// </remarks>
public interface IContractSerializer
{
    /// <summary>
    /// Serializes an action for sending to the server; streams held by the action are extracted into <see cref="SerializedRequest.Streams"/>.
    /// </summary>
    /// <param name="request">Action to send.</param>
    SerializedRequest SerializeRequest(IMediatorAction request);

    /// <summary>
    /// Creates the action from a received request.
    /// </summary>
    /// <param name="requestBody">JSON part of the request.</param>
    /// <param name="streams">Streams received together with the JSON, matched to the action's stream properties.</param>
    /// <exception cref="MediatorHttpException">The body is not a valid contract or names a type that is not credible.</exception>
    IMediatorAction DeserializeRequest(string requestBody, ICollection<StreamContract> streams);

    /// <summary>
    /// Creates the action from a received request body read as a UTF-8 stream. The server uses this for a JSON body sent by POST.
    /// </summary>
    /// <remarks>
    /// Reading the stream directly avoids holding the whole body as a string. The default implementation reads the stream into
    /// a string and calls <see cref="DeserializeRequest(string, ICollection{StreamContract})"/>, so a custom serializer keeps
    /// working without change; override it to deserialize from the stream.
    /// </remarks>
    /// <param name="requestBody">UTF-8 JSON body of the request. Not disposed by this method.</param>
    /// <param name="streams">Streams received together with the JSON, matched to the action's stream properties.</param>
    /// <param name="cancellationToken">Aborts reading the body.</param>
    /// <exception cref="MediatorHttpException">The body is not a valid contract or names a type that is not credible.</exception>
    async Task<IMediatorAction> DeserializeRequestAsync(Stream requestBody, ICollection<StreamContract> streams, CancellationToken cancellationToken)
    {
        var body = await ReadToEndAsync(requestBody, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(body))
        {
            throw MediatorHttpException.CreateForInvalidRequest();
        }

        return DeserializeRequest(body, streams);
    }

    /// <summary>
    /// Serializes the response that the server sends back to the client.
    /// </summary>
    /// <param name="response">Response to send.</param>
    string SerializeResponse(IMediatorResponse response);

    /// <summary>
    /// Creates the response from the body received from the server.
    /// </summary>
    /// <param name="response">JSON body of the response.</param>
    /// <typeparam name="TResult">Result type the action declares.</typeparam>
    /// <exception cref="MediatorHttpException">The body is not a valid contract or names a type that is not credible.</exception>
    IMediatorResponse<TResult> DeserializeResponse<TResult>(string response);

    /// <summary>
    /// Creates the response from the body received from the server, read as a UTF-8 stream. The client uses this for every response.
    /// </summary>
    /// <remarks>
    /// Reading the stream directly avoids holding the whole body as a string. The default implementation reads the stream into
    /// a string and calls <see cref="DeserializeResponse{TResult}(string)"/>, so a custom serializer keeps working without change;
    /// override it to deserialize from the stream.
    /// </remarks>
    /// <param name="response">UTF-8 JSON body of the response. Not disposed by this method.</param>
    /// <param name="cancellationToken">Aborts reading the body.</param>
    /// <typeparam name="TResult">Result type the action declares.</typeparam>
    /// <exception cref="MediatorHttpException">The body is not a valid contract or names a type that is not credible.</exception>
    async Task<IMediatorResponse<TResult>> DeserializeResponseAsync<TResult>(Stream response, CancellationToken cancellationToken)
    {
        var body = await ReadToEndAsync(response, cancellationToken).ConfigureAwait(false);
        return DeserializeResponse<TResult>(body);
    }

    private static async Task<string> ReadToEndAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
#if NET7_0_OR_GREATER
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
#else
        cancellationToken.ThrowIfCancellationRequested();
        return await reader.ReadToEndAsync().ConfigureAwait(false);
#endif
    }
}