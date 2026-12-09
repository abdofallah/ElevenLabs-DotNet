// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.TextToSpeech
{
    /// <summary>
    /// Access to convert text to synthesized speech.
    /// </summary>
    public sealed class TextToSpeechEndpoint : ElevenLabsBaseEndPoint
    {
        private const string HistoryItemId = "history-item-id";
        private const string OutputFormatParameter = "output_format";
        private const string OptimizeStreamingLatencyParameter = "optimize_streaming_latency";
        private const string EnableLoggingParameter = "enable_logging";

        /// <summary>
        /// When set to <c>true</c>, zero retention mode will be used for the request.
        /// This will mean history features are unavailable for this request, including request stitching.
        /// Zero retention mode may only be used by enterprise customers.
        /// </summary>
        public bool? DisableRetention { get; set; }

        public TextToSpeechEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "text-to-speech";

        /// <summary>
        /// Converts text into speech using a voice of your choice and returns audio.
        /// </summary>
        /// <param name="request"><see cref="TextToSpeechRequest"/>.</param>
        /// <param name="partialClipCallback">
        /// Optional, Callback to enable streaming audio as it comes in.<br/>
        /// Returns partial <see cref="VoiceClip"/>.
        /// </param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoiceClip"/>.</returns>
        public async Task<VoiceClip> TextToSpeechAsync(TextToSpeechRequest request, Func<VoiceClip, Task> partialClipCallback = null, CancellationToken cancellationToken = default)
        {
            request.VoiceSettings ??= await client.VoicesEndpoint.GetDefaultVoiceSettingsAsync(cancellationToken);
            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            var parameters = new Dictionary<string, string>
            {
                { OutputFormatParameter, request.OutputFormat.ToString().ToLower() }
            };

            if (DisableRetention.HasValue)
            {
                parameters.Add(EnableLoggingParameter, DisableRetention.GetValueOrDefault().ToString().ToLower());
            }

            var endpoint = $"/{request.Voice.Id}";

            if (partialClipCallback != null)
            {
                endpoint += "/stream";
            }

            if (request.WithTimestamps)
            {
                endpoint += "/with-timestamps";
            }

            using var postRequest = new HttpRequestMessage(HttpMethod.Post, GetUrl(endpoint, parameters));
            postRequest.Content = payload;
            var requestOption = partialClipCallback == null
                ? HttpCompletionOption.ResponseContentRead
                : HttpCompletionOption.ResponseHeadersRead;
            using var response = await client.Client.SendAsync(postRequest, requestOption, cancellationToken);
            await response.CheckResponseAsync(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
            var clipId = response.Headers.GetValues(HistoryItemId).FirstOrDefault();

            if (string.IsNullOrWhiteSpace(clipId))
            {
                throw new ArgumentException("Failed to parse clip id!");
            }

            return request.WithTimestamps
                ? await StreamWithTimeStampsAsync(response).ConfigureAwait(false)
                : await StreamAsync(response).ConfigureAwait(false);

            async Task<VoiceClip> StreamWithTimeStampsAsync(HttpResponseMessage messageResponse)
            {
                await using var audioDataStream = new MemoryStream();
                var accumulatedTranscriptData = new List<TimestampedTranscriptCharacter>();

                await messageResponse.ReadTimestampedStreamAsync<TranscriptionResponse>(async transcriptData =>
                {
                    var timestampedTranscriptCharacters = (TimestampedTranscriptCharacter[])transcriptData.Alignment ?? [];

                    if (partialClipCallback != null)
                    {
                        try
                        {
                            var partialClip = new VoiceClip(clipId, request.Text, request.Voice, transcriptData.AudioBytes, request.OutputFormat.GetSampleRate())
                            {
                                TimestampedTranscriptCharacters = timestampedTranscriptCharacters
                            };
                            await partialClipCallback(partialClip).ConfigureAwait(false);
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine(e);
                        }
                    }

                    accumulatedTranscriptData.AddRange(timestampedTranscriptCharacters);
                    await audioDataStream.WriteAsync(transcriptData.AudioBytes, cancellationToken).ConfigureAwait(false);
                }, cancellationToken).ConfigureAwait(false);

                return new VoiceClip(clipId, request.Text, request.Voice, new ReadOnlyMemory<byte>(audioDataStream.GetBuffer(), 0, (int)audioDataStream.Length), request.OutputFormat.GetSampleRate())
                {
                    TimestampedTranscriptCharacters = accumulatedTranscriptData.ToArray()
                };
            }

            async Task<VoiceClip> StreamAsync(HttpResponseMessage messageResponse)
            {
                var audioBytes = await messageResponse.ReadAudioStreamAsync(
                    partialClipCallback == null
                        ? null
                        : chunk => partialClipCallback(new VoiceClip(clipId, request.Text, request.Voice, chunk, request.OutputFormat.GetSampleRate())),
                    cancellationToken).ConfigureAwait(false);

                return new VoiceClip(clipId, request.Text, request.Voice, audioBytes, request.OutputFormat.GetSampleRate());
            }
        }

        public async Task<TextToSpeechSession> CreateTextToSpeechSessionAsync(TextToSpeechSessionConfiguration configuration, CancellationToken cancellationToken = default)
        {
            if (configuration == null)
            {
                throw new NullReferenceException(nameof(configuration));
            }

            var endpoint = GetWebsocketUri($"{configuration.Voice.Id}/stream-input", configuration.ToQueryParams());
            var websocket = new WebSocket(endpoint, new Dictionary<string, string>
            {
                { "User-Agent", "ElevenLabs-DotNet " },
                { "xi-api-key", client.ElevenLabsAuthentication.ApiKey }
            });
            var session = new TextToSpeechSession(websocket, EnableDebug);
            var initializeSessionTcs = new TaskCompletionSource<bool>();

            try
            {
                session.OnEventReceived += OnEventReceived;
                session.OnError += OnError;
                await session.ConnectAsync(cancellationToken).ConfigureAwait(false);
                await initializeSessionTcs.Task.WithCancellation(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                session.OnError -= OnError;
                session.OnEventReceived -= OnEventReceived;
            }

            return session;

            void OnError(Exception e)
                => initializeSessionTcs.SetException(e);

            void OnEventReceived(IServerEvent @event)
            {
                try
                {
                    switch (@event)
                    {
                        default:
                            initializeSessionTcs.TrySetResult(true);
                            break;
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                    initializeSessionTcs.TrySetException(e);
                }
            }
        }
    }
}
