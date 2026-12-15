using Pipaslot.Mediator.Abstractions;
using Pipaslot.Mediator.Http.Configuration;
using Pipaslot.Mediator.Http.Serialization.V3.Converters;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Pipaslot.Mediator.Http.Serialization.V3;// TODO get rid of the V3 namespace

internal class JsonContractSerializer : IContractSerializer
{
    private readonly JsonSerializerOptions _defaultOptions;
    // Cached like _defaultOptions: options created per call would rebuild the serializer's type metadata on every request
    private readonly JsonSerializerOptions _requestOptions;
    private readonly ICredibleProvider _credibleProvider;
    private readonly IMediatorOptions _mediatorOptions;

    public JsonContractSerializer(ICredibleProvider credibleProvider, IMediatorOptions mediatorOptions)
    {
        _credibleProvider = credibleProvider;
        _mediatorOptions = mediatorOptions;
        _defaultOptions = CreateOptions();
        _requestOptions = CreateOptions();
        _requestOptions.Converters.Add(new StreamExtractingConverter());
    }

    private JsonSerializerOptions CreateOptions() => new()
    {
        IgnoreReadOnlyProperties = _mediatorOptions.IgnoreReadOnlyProperties,
        PropertyNamingPolicy = null,
        Converters =
        {
            new InterfaceConverter<IMediatorAction>(_credibleProvider),
            new MediatorResponseConverter(_credibleProvider),
            new InterfaceConverterFactory(_credibleProvider)
        }
    };


    public SerializedRequest SerializeRequest(IMediatorAction request)
    {
        using var streamScope = StreamExtractingConverter.BeginScope();
        var json = JsonSerializer.Serialize(request, typeof(IMediatorAction), _requestOptions);
        return new SerializedRequest(json, streamScope.GetStreams());
    }

    public IMediatorAction DeserializeRequest(string body, ICollection<StreamContract> streams)
    {
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var streamScope = StreamExtractingConverter.BeginScope(streams);
                var contract = JsonSerializer.Deserialize<IMediatorAction>(body, _requestOptions);
                if (contract != null)
                {
                    return contract;
                }
            }
            catch (Exception e) when (e is not MediatorException && e is not MediatorHttpException)
            {
                throw MediatorHttpException.CreateForInvalidRequest(e);
            }
        }

        throw MediatorHttpException.CreateForInvalidRequest();
    }

    public async Task<IMediatorAction> DeserializeRequestAsync(Stream requestBody, ICollection<StreamContract> streams, CancellationToken cancellationToken)
    {
        IMediatorAction? contract;
        try
        {
            using var streamScope = StreamExtractingConverter.BeginScope(streams);
            contract = await JsonSerializer.DeserializeAsync<IMediatorAction>(requestBody, _requestOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (IsInvalidContract(e))
        {
            throw MediatorHttpException.CreateForInvalidRequest(e);
        }

        return contract ?? throw MediatorHttpException.CreateForInvalidRequest();
    }

    public string SerializeResponse(IMediatorResponse response)
    {
        return JsonSerializer.Serialize(response, _defaultOptions);
    }

    public IMediatorResponse<TResult> DeserializeResponse<TResult>(string response)
    {
        if (!string.IsNullOrWhiteSpace(response))
        {
            try
            {
                var serializedResult = JsonSerializer.Deserialize<IMediatorResponse>(response, _defaultOptions);
                if (serializedResult != null)
                {
                    return new MediatorResponse<TResult>(serializedResult.Success, serializedResult.Results);
                }
            }
            catch (Exception e) when (e is not MediatorException && e is not MediatorHttpException)
            {
                throw MediatorHttpException.CreateForInvalidResponse(e);
            }
        }

        throw MediatorHttpException.CreateForInvalidResponse();
    }

    public async Task<IMediatorResponse<TResult>> DeserializeResponseAsync<TResult>(Stream response, CancellationToken cancellationToken)
    {
        IMediatorResponse? serializedResult;
        try
        {
            serializedResult = await JsonSerializer.DeserializeAsync<IMediatorResponse>(response, _defaultOptions, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (IsInvalidContract(e))
        {
            throw MediatorHttpException.CreateForInvalidResponse(e);
        }

        return serializedResult is not null
            ? new MediatorResponse<TResult>(serializedResult.Success, serializedResult.Results)
            : throw MediatorHttpException.CreateForInvalidResponse();
    }

    /// <summary>
    /// A failure of the payload itself. Reading the stream can also fail for reasons that are not the contract's (connection
    /// lost, server body size limit, cancellation); those propagate unchanged so the caller can report them as such.
    /// </summary>
    private static bool IsInvalidContract(Exception e) =>
        e is not MediatorException
            and not MediatorHttpException
            and not IOException
            and not OperationCanceledException;
}