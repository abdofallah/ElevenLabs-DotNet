// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Agents
{
    /// <summary>
    /// Represents a JSON event received from an ElevenLabs Conversational AI WebSocket session.
    /// </summary>
    public sealed class ConversationalAiServerEvent
    {
        public string? Type { get; init; }

        public string RawJson { get; init; } = string.Empty;

        public JsonElement Payload { get; init; }
    }

    /// <summary>
    /// Thin handwritten WebSocket session adapter for ElevenLabs Conversational AI (<c>wss://api.elevenlabs.io/v1/convai/conversation</c>).
    /// </summary>
    public sealed class ConversationalAiSession : IAsyncDisposable
    {
        private readonly ElevenLabsClient client;
        private readonly ClientWebSocket socket;
        private readonly bool useSignedUrl;
        private bool disposed;

        public ConversationalAiSession(ElevenLabsClient client, Uri endpointUri, bool useSignedUrl = false)
        {
            this.client = client ?? throw new ArgumentNullException(nameof(client));
            EndpointUri = endpointUri ?? throw new ArgumentNullException(nameof(endpointUri));
            this.useSignedUrl = useSignedUrl;
            socket = new ClientWebSocket();
        }

        public Uri EndpointUri { get; }

        public WebSocketState State => socket.State;

        public async Task ConnectAsync(CancellationToken cancellationToken = default)
        {
            if (!useSignedUrl)
            {
                foreach (var (key, value) in client.GetDefaultWebSocketHeaders())
                {
                    socket.Options.SetRequestHeader(key, value);
                }
            }

            await socket.ConnectAsync(EndpointUri, cancellationToken).ConfigureAwait(false);
        }

        public Task SendUserAudioChunkAsync(ReadOnlyMemory<byte> audioBytes, CancellationToken cancellationToken = default)
        {
            var payload = JsonSerializer.Serialize(new
            {
                user_audio_chunk = Convert.ToBase64String(audioBytes.Span)
            }, ElevenLabsClient.JsonSerializationOptions);
            return SendRawJsonAsync(payload, cancellationToken);
        }

        public Task SendUserMessageAsync(string text, CancellationToken cancellationToken = default)
        {
            var payload = JsonSerializer.Serialize(new
            {
                type = "user_message",
                text
            }, ElevenLabsClient.JsonSerializationOptions);
            return SendRawJsonAsync(payload, cancellationToken);
        }

        public Task SendContextualUpdateAsync(string text, CancellationToken cancellationToken = default)
        {
            var payload = JsonSerializer.Serialize(new
            {
                type = "contextual_update",
                text
            }, ElevenLabsClient.JsonSerializationOptions);
            return SendRawJsonAsync(payload, cancellationToken);
        }

        public Task SendPongAsync(long eventId, CancellationToken cancellationToken = default)
        {
            var payload = JsonSerializer.Serialize(new
            {
                type = "pong",
                event_id = eventId
            }, ElevenLabsClient.JsonSerializationOptions);
            return SendRawJsonAsync(payload, cancellationToken);
        }

        public Task SendRawJsonAsync(string json, CancellationToken cancellationToken = default)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            return socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken);
        }

        public async IAsyncEnumerable<ConversationalAiServerEvent> ReceiveEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var buffer = new byte[16 * 1024];
            using var messageStream = new MemoryStream();

            while (!cancellationToken.IsCancellationRequested && socket.State == WebSocketState.Open)
            {
                messageStream.SetLength(0);
                WebSocketReceiveResult result;

                do
                {
                    result = await socket.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        yield break;
                    }

                    messageStream.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    continue;
                }

                var rawJson = Encoding.UTF8.GetString(messageStream.GetBuffer(), 0, (int)messageStream.Length);
                yield return ParseServerEvent(rawJson);
            }
        }

        public async Task CloseAsync(WebSocketCloseStatus closeStatus = WebSocketCloseStatus.NormalClosure, string? statusDescription = "Closing", CancellationToken cancellationToken = default)
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await socket.CloseAsync(closeStatus, statusDescription, cancellationToken).ConfigureAwait(false);
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            try
            {
                if (socket.State == WebSocketState.Open)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Disposing", CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch (WebSocketException)
            {
                // Ignore transport errors during disposal.
            }
            finally
            {
                socket.Dispose();
            }
        }

        public static ConversationalAiServerEvent ParseServerEvent(string rawJson)
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement.Clone();
            string? eventType = null;
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("type", out var typeProp) &&
                typeProp.ValueKind == JsonValueKind.String)
            {
                eventType = typeProp.GetString();
            }

            return new ConversationalAiServerEvent
            {
                Type = eventType,
                RawJson = rawJson,
                Payload = root
            };
        }
    }

    public partial class AgentsEndpoint
    {
        /// <summary>
        /// Builds the Conversational AI WebSocket endpoint URI for the specified agent ID.
        /// </summary>
        public Uri GetConversationalAiWebSocketUri(string agentId)
        {
            if (string.IsNullOrWhiteSpace(agentId))
            {
                throw new ArgumentException("Agent ID is required.", nameof(agentId));
            }

            var uri = BuildWebsocketUri("/conversation", new[]
            {
                new KeyValuePair<string, string>("agent_id", agentId)
            });
            return new Uri(uri);
        }

        /// <summary>
        /// Creates a <see cref="ConversationalAiSession"/> using API key authentication for the given agent ID.
        /// </summary>
        public ConversationalAiSession CreateConversationalAiSession(string agentId)
            => new(client, GetConversationalAiWebSocketUri(agentId), useSignedUrl: false);

        /// <summary>
        /// Creates a <see cref="ConversationalAiSession"/> using a pre-signed conversation WebSocket URL.
        /// </summary>
        public ConversationalAiSession CreateConversationalAiSessionFromSignedUrl(string signedUrl)
        {
            if (string.IsNullOrWhiteSpace(signedUrl))
            {
                throw new ArgumentException("Signed URL is required.", nameof(signedUrl));
            }

            return new ConversationalAiSession(client, new Uri(signedUrl), useSignedUrl: true);
        }
    }
}
