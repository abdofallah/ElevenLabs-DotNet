// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.VoiceChanger
{
    /// <summary>
    /// Access to the Voice Changer (Speech-to-Speech) API for converting speech audio into another voice.
    /// </summary>
    public sealed class VoiceChangerEndpoint : ElevenLabsBaseEndPoint
    {
        private const string OutputFormatParameter = "output_format";
        private const string EnableLoggingParameter = "enable_logging";

        public VoiceChangerEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "voice-changer";

        /// <summary>
        /// Transforms audio from one voice to another.
        /// When <paramref name="partialClipCallback"/> is provided, uses the streaming endpoint (<c>/v1/voice-changer/{voice_id}/stream</c>);
        /// otherwise uses the standard endpoint (<c>/v1/voice-changer/{voice_id}</c>).
        /// </summary>
        /// <param name="request"><see cref="VoiceChangerRequest"/>.</param>
        /// <param name="partialClipCallback">Optional callback invoked as partial <see cref="VoiceClip"/> audio chunks arrive.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoiceClip"/> containing the converted audio.</returns>
        public Task<VoiceClip> SpeechToSpeechAsync(
            VoiceChangerRequest request,
            Func<VoiceClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
            => ConvertInternalAsync(request, stream: partialClipCallback != null, partialClipCallback, cancellationToken);

        /// <summary>
        /// Streams audio transformed from one voice to another using <c>POST /v1/voice-changer/{voice_id}/stream</c>.
        /// </summary>
        /// <param name="request"><see cref="VoiceChangerRequest"/>.</param>
        /// <param name="partialClipCallback">Optional callback invoked as partial <see cref="VoiceClip"/> audio chunks arrive.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoiceClip"/> containing the complete converted audio.</returns>
        public Task<VoiceClip> StreamSpeechToSpeechAsync(
            VoiceChangerRequest request,
            Func<VoiceClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
            => ConvertInternalAsync(request, stream: true, partialClipCallback, cancellationToken);

        private async Task<VoiceClip> ConvertInternalAsync(
            VoiceChangerRequest request,
            bool stream,
            Func<VoiceClip, Task> partialClipCallback,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var content = new MultipartFormDataContent();
            await content.AppendFileToFormAsync("audio", request.AudioStream, request.FileName, cancellationToken: cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(request.Model?.Id))
            {
                content.Add(new StringContent(request.Model.Id), "model_id");
            }

            if (request.VoiceSettings != null)
            {
                var serializedSettings = JsonSerializer.Serialize(request.VoiceSettings, ElevenLabsClient.JsonSerializationOptions);
                content.Add(new StringContent(serializedSettings), "voice_settings");
            }

            if (request.Seed.HasValue)
            {
                content.Add(new StringContent(request.Seed.Value.ToString()), "seed");
            }

            content.Add(new StringContent(request.RemoveBackgroundNoise.ToString().ToLowerInvariant()), "remove_background_noise");

            if (request.FileFormat.HasValue)
            {
                content.Add(new StringContent(request.FileFormat.Value.ToApiString()), "file_format");
            }

            var parameters = new Dictionary<string, string>
            {
                { OutputFormatParameter, request.OutputFormat.ToString().ToLowerInvariant() }
            };

            if (request.EnableLogging.HasValue)
            {
                parameters.Add(EnableLoggingParameter, request.EnableLogging.Value.ToString().ToLowerInvariant());
            }

            var endpoint = stream
                ? $"/{request.Voice.Id}/stream"
                : $"/{request.Voice.Id}";

            using var postRequest = new HttpRequestMessage(HttpMethod.Post, GetUrl(endpoint, parameters))
            {
                Content = content
            };

            using var response = stream
                ? await ServerSentEventStreamAsync(postRequest, cancellationToken).ConfigureAwait(false)
                : await SendAsync(postRequest, cancellationToken).ConfigureAwait(false);

            await response.CheckResponseAsync(EnableDebug, content, cancellationToken).ConfigureAwait(false);
            var clipId = response.GetHistoryItemId() ?? Guid.NewGuid().ToString();
            var sampleRate = request.OutputFormat.GetSampleRate();

            var audioBytes = await response.ReadAudioStreamAsync(
                partialClipCallback == null
                    ? null
                    : chunk => partialClipCallback(new VoiceClip(clipId, string.Empty, request.Voice, chunk, sampleRate)),
                cancellationToken).ConfigureAwait(false);

            return new VoiceClip(clipId, string.Empty, request.Voice, audioBytes, sampleRate);
        }
    }
}
