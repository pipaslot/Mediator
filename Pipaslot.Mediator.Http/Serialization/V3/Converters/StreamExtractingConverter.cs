using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace Pipaslot.Mediator.Http.Serialization.V3.Converters;

/// <summary>
/// Replaces stream properties of an action by an identifier on write and resolves the identifier back to the received stream on read.
/// </summary>
/// <remarks>
/// The converter itself is stateless so that it can live in a cached <see cref="JsonSerializerOptions"/> (creating options per
/// call discards the serializer's metadata cache). The streams of one serialization call are held by a <see cref="Scope"/>,
/// which flows with the current async context, so concurrent calls never see each other's streams.
/// </remarks>
internal sealed class StreamExtractingConverter : JsonConverter<Stream>
{
    private static readonly AsyncLocal<Dictionary<string, Stream>?> CurrentStorage = new();

    /// <summary>
    /// Starts a scope holding the streams of one serialization call. Dispose it once the call finished.
    /// </summary>
    /// <param name="streams">Streams received together with the JSON, or null when serializing.</param>
    public static Scope BeginScope(ICollection<StreamContract>? streams = null)
    {
        var storage = new Dictionary<string, Stream>();
        if (streams is not null)
        {
            foreach (var contract in streams)
            {
                storage[contract.Id] = contract.Stream;
            }
        }

        var previous = CurrentStorage.Value;
        CurrentStorage.Value = storage;
        return new Scope(storage, previous);
    }

    public override Stream? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected a string identifier for Stream.");

        var path = reader.GetString()!;

        // Retrieve the stored stream by its identifier
        return GetStorage().TryGetValue(path, out var stream) ? stream : Stream.Null;
    }

    public override void Write(Utf8JsonWriter writer, Stream value, JsonSerializerOptions options)
    {
        var path = "stream:" + Guid.NewGuid(); // Generate a unique identifier

        // Store the stream for the caller of the scope, which sends it next to the JSON
        GetStorage()[path] = value;

        // Serialize only the identifier
        writer.WriteStringValue(path);
    }

    private static Dictionary<string, Stream> GetStorage()
    {
        return CurrentStorage.Value
               ?? throw new InvalidOperationException($"{nameof(StreamExtractingConverter)} was used outside of {nameof(BeginScope)}.");
    }

    /// <summary>
    /// Streams of one serialization call; restores the previous scope on dispose.
    /// </summary>
    internal readonly struct Scope : IDisposable
    {
        private readonly Dictionary<string, Stream> _storage;
        private readonly Dictionary<string, Stream>? _previous;

        internal Scope(Dictionary<string, Stream> storage, Dictionary<string, Stream>? previous)
        {
            _storage = storage;
            _previous = previous;
        }

        public ICollection<StreamContract> GetStreams() => _storage
            .Select(p => new StreamContract(p.Key, p.Value))
            .ToList();

        public void Dispose()
        {
            CurrentStorage.Value = _previous;
        }
    }
}
