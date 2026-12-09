// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.TextToDialogue
{
    /// <summary>
    /// Access to the Text-to-Dialogue API for synthesizing multi-speaker conversations with optional streaming and timestamps.
    /// </summary>
    public sealed class TextToDialogueEndpoint : ElevenLabsBaseEndPoint
    {
        private const string OutputFormatParameter = "output_format";
        private const string EnableLoggingParameter = "enable_logging";

        public TextToDialogueEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "text-to-dialogue";

        /// <summary>
        /// Converts ordered multi-voice dialogue inputs into audio.
        /// Route is automatically chosen from <paramref name="partialClipCallback"/> and <see cref="TextToDialogueRequest.WithTimestamps"/>.
        /// </summary>
        public Task<DialogueClip> TextToDialogueAsync(
            TextToDialogueRequest request,
            Func<DialogueClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            return SendDialogueRequestAsync(
                request,
                stream: partialClipCallback != null,
                withTimestamps: request.WithTimestamps,
                partialClipCallback,
                cancellationToken);
        }

        /// <summary>
        /// Streams multi-voice dialogue audio using <c>POST /v1/text-to-dialogue/stream</c>.
        /// </summary>
        public Task<DialogueClip> StreamTextToDialogueAsync(
            TextToDialogueRequest request,
            Func<DialogueClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
            => SendDialogueRequestAsync(request, stream: true, withTimestamps: false, partialClipCallback, cancellationToken);

        /// <summary>
        /// Synthesizes multi-voice dialogue audio with character timestamps and voice segments using <c>POST /v1/text-to-dialogue/with-timestamps</c>.
        /// </summary>
        public Task<DialogueClip> TextToDialogueWithTimestampsAsync(
            TextToDialogueRequest request,
            CancellationToken cancellationToken = default)
            => SendDialogueRequestAsync(request, stream: false, withTimestamps: true, partialClipCallback: null, cancellationToken);

        /// <summary>
        /// Streams multi-voice dialogue audio with character timestamps and voice segments using <c>POST /v1/text-to-dialogue/stream/with-timestamps</c>.
        /// </summary>
        public Task<DialogueClip> StreamTextToDialogueWithTimestampsAsync(
            TextToDialogueRequest request,
            Func<DialogueClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
            => SendDialogueRequestAsync(request, stream: true, withTimestamps: true, partialClipCallback, cancellationToken);

        private async Task<DialogueClip> SendDialogueRequestAsync(
            TextToDialogueRequest request,
            bool stream,
            bool withTimestamps,
            Func<DialogueClip, Task> partialClipCallback,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            var parameters = new Dictionary<string, string>
            {
                { OutputFormatParameter, request.OutputFormat.ToString().ToLowerInvariant() }
            };

            if (request.EnableLogging.HasValue)
            {
                parameters.Add(EnableLoggingParameter, request.EnableLogging.Value.ToString().ToLowerInvariant());
            }

            var endpoint = (stream, withTimestamps) switch
            {
                (false, false) => string.Empty,
                (true, false) => "/stream",
                (false, true) => "/with-timestamps",
                (true, true) => "/stream/with-timestamps"
            };

            using var postRequest = new HttpRequestMessage(HttpMethod.Post, GetUrl(endpoint, parameters))
            {
                Content = payload
            };

            using var response = stream
                ? await ServerSentEventStreamAsync(postRequest, cancellationToken).ConfigureAwait(false)
                : await SendAsync(postRequest, cancellationToken).ConfigureAwait(false);

            await response.CheckResponseAsync(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
            var clipId = response.GetHistoryItemId() ?? Guid.NewGuid().ToString();
            var combinedText = string.Join("\n", request.Inputs.Select(i => i.Text));
            var sampleRate = request.OutputFormat.GetSampleRate();

            if (!withTimestamps)
            {
                var audioBytes = await response.ReadAudioStreamAsync(
                    partialClipCallback == null
                        ? null
                        : chunk => partialClipCallback(new DialogueClip(clipId, combinedText, chunk, sampleRate)),
                    cancellationToken).ConfigureAwait(false);

                return new DialogueClip(clipId, combinedText, audioBytes, sampleRate);
            }

            await using var audioDataStream = new MemoryStream();
            var accumulatedAlignment = new List<TimestampedTranscriptCharacter>();
            var accumulatedNormalizedAlignment = new List<TimestampedTranscriptCharacter>();
            var accumulatedSegments = new List<VoiceSegment>();

            await response.ReadTimestampedStreamAsync<DialogueTimestampResponse>(async chunk =>
            {
                var alignment = (TimestampedTranscriptCharacter[])chunk.Alignment ?? [];
                var normalizedAlignment = (TimestampedTranscriptCharacter[])chunk.NormalizedAlignment ?? [];
                var segments = chunk.VoiceSegments ?? [];

                if (partialClipCallback != null)
                {
                    try
                    {
                        var partialClip = new DialogueClip(clipId, combinedText, chunk.AudioBytes, sampleRate)
                        {
                            TimestampedTranscriptCharacters = alignment,
                            NormalizedTimestampedTranscriptCharacters = normalizedAlignment,
                            VoiceSegments = segments
                        };
                        await partialClipCallback(partialClip).ConfigureAwait(false);
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine(e);
                    }
                }

                accumulatedAlignment.AddRange(alignment);
                accumulatedNormalizedAlignment.AddRange(normalizedAlignment);
                accumulatedSegments.AddRange(segments);

                if (!chunk.AudioBytes.IsEmpty)
                {
                    await audioDataStream.WriteAsync(chunk.AudioBytes, cancellationToken).ConfigureAwait(false);
                }
            }, cancellationToken).ConfigureAwait(false);

            return new DialogueClip(clipId, combinedText, new ReadOnlyMemory<byte>(audioDataStream.GetBuffer(), 0, (int)audioDataStream.Length), sampleRate)
            {
                TimestampedTranscriptCharacters = accumulatedAlignment.ToArray(),
                NormalizedTimestampedTranscriptCharacters = accumulatedNormalizedAlignment.ToArray(),
                VoiceSegments = accumulatedSegments
            };
        }
    }
}
