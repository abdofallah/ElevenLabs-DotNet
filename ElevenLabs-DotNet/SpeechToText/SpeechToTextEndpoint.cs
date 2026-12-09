// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.SpeechToText
{
    /// <summary>
    /// Access to speech-to-text transcription.
    /// </summary>
    public sealed class SpeechToTextEndpoint : ElevenLabsBaseEndPoint
    {
        public SpeechToTextEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "speech-to-text";

        /// <summary>
        /// Transcribe an audio or video file.
        /// </summary>
        /// <param name="request"><see cref="SpeechToTextRequest"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="SpeechToTextResponse"/>.</returns>
        public Task<SpeechToTextResponse> ConvertAsync(SpeechToTextRequest request, CancellationToken cancellationToken = default)
            => ConvertAsync<SpeechToTextResponse>(request, cancellationToken);

        /// <summary>
        /// Transcribe a multichannel audio or video file into separate channel transcripts.
        /// </summary>
        /// <param name="request"><see cref="SpeechToTextRequest"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="MultichannelSpeechToTextResponse"/>.</returns>
        public Task<MultichannelSpeechToTextResponse> ConvertMultichannelAsync(SpeechToTextRequest request, CancellationToken cancellationToken = default)
            => ConvertAsync<MultichannelSpeechToTextResponse>(request, cancellationToken);

        /// <summary>
        /// Submit a transcription request configured for asynchronous webhook delivery.
        /// </summary>
        /// <param name="request"><see cref="SpeechToTextRequest"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="SpeechToTextWebhookResponse"/>.</returns>
        public Task<SpeechToTextWebhookResponse> ConvertWebhookAsync(SpeechToTextRequest request, CancellationToken cancellationToken = default)
            => ConvertAsync<SpeechToTextWebhookResponse>(request, cancellationToken);

        /// <summary>
        /// Transcribe an audio or video file and deserialize into the requested response model.
        /// </summary>
        /// <typeparam name="TResponse">Expected response type (e.g. <see cref="SpeechToTextResponse"/>, <see cref="MultichannelSpeechToTextResponse"/>, or <see cref="SpeechToTextWebhookResponse"/>).</typeparam>
        /// <param name="request"><see cref="SpeechToTextRequest"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>Deserialized <typeparamref name="TResponse"/>.</returns>
        public async Task<TResponse> ConvertAsync<TResponse>(SpeechToTextRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.ModelId))
            {
                throw new ArgumentException("ModelId cannot be null or whitespace.", nameof(request));
            }

            if (request.AudioFile == null &&
                string.IsNullOrWhiteSpace(request.SourceUrl) &&
                string.IsNullOrWhiteSpace(request.CloudStorageUrl))
            {
                throw new ArgumentException("At least one of AudioFile, SourceUrl, or CloudStorageUrl must be provided.", nameof(request));
            }

            using var content = new MultipartFormDataContent();

            content.Add(new StringContent(request.ModelId), "model_id");

            if (request.AudioFile != null)
            {
                var fileName = ResolveFileName(request);
                await content.AppendFileToFormAsync("file", request.AudioFile, fileName, null, cancellationToken).ConfigureAwait(false);
            }

            AddStringIfNotEmpty(content, "language_code", request.LanguageCode);
            AddRepeatedStrings(content, "secondary_language_codes", request.SecondaryLanguageCodes);
            AddStringIfNotEmpty(content, "numbers_format", request.NumbersFormat);
            AddStringIfNotEmpty(content, "transcript_edit", request.TranscriptEdit);
            content.Add(new StringContent(FormatBoolean(request.TagAudioEvents)), "tag_audio_events");

            if (request.NumSpeakers.HasValue)
            {
                content.Add(new StringContent(request.NumSpeakers.Value.ToString(CultureInfo.InvariantCulture)), "num_speakers");
            }

            AddStringIfNotEmpty(content, "timestamps_granularity", request.TimestampsGranularity);
            content.Add(new StringContent(FormatBoolean(request.Diarize)), "diarize");

            if (request.DiarizationThreshold.HasValue)
            {
                content.Add(new StringContent(request.DiarizationThreshold.Value.ToString(CultureInfo.InvariantCulture)), "diarization_threshold");
            }

            if (request.AdditionalFormats is { Count: > 0 })
            {
                var additionalFormatsJson = JsonSerializer.Serialize(request.AdditionalFormats, ElevenLabsClient.JsonSerializationOptions);
                content.Add(new StringContent(additionalFormatsJson), "additional_formats");
            }

            AddStringIfNotEmpty(content, "file_format", request.FileFormat);
            AddStringIfNotEmpty(content, "cloud_storage_url", request.CloudStorageUrl);
            AddStringIfNotEmpty(content, "source_url", request.SourceUrl);
            AddOptionalBoolean(content, "webhook", request.Webhook);
            AddStringIfNotEmpty(content, "webhook_id", request.WebhookId);

            if (request.Temperature.HasValue)
            {
                content.Add(new StringContent(request.Temperature.Value.ToString(CultureInfo.InvariantCulture)), "temperature");
            }

            if (request.Seed.HasValue)
            {
                content.Add(new StringContent(request.Seed.Value.ToString(CultureInfo.InvariantCulture)), "seed");
            }

            AddOptionalBoolean(content, "use_multi_channel", request.UseMultiChannel);
            AddStringIfNotEmpty(content, "multichannel_output_style", request.MultichannelOutputStyle);

            if (request.WebhookMetadata is string metadataString)
            {
                AddStringIfNotEmpty(content, "webhook_metadata", metadataString);
            }
            else if (request.WebhookMetadata != null)
            {
                var metadataJson = JsonSerializer.Serialize(request.WebhookMetadata, ElevenLabsClient.JsonSerializationOptions);
                content.Add(new StringContent(metadataJson), "webhook_metadata");
            }

            AddRepeatedStrings(content, "entity_detection", request.EntityDetection);
            AddOptionalBoolean(content, "no_verbatim", request.NoVerbatim);
            AddOptionalBoolean(content, "use_speaker_library", request.UseSpeakerLibrary);
            AddOptionalBoolean(content, "detect_speaker_roles", request.DetectSpeakerRoles);
            AddOptionalBoolean(content, "infer_speaker_names", request.InferSpeakerNames);
            AddRepeatedStrings(content, "entity_redaction", request.EntityRedaction);
            AddStringIfNotEmpty(content, "entity_redaction_mode", request.EntityRedactionMode);
            AddRepeatedStrings(content, "keyterms", request.Keyterms);

            Dictionary<string, string> queryParameters = null;

            if (!string.IsNullOrWhiteSpace(request.Token))
            {
                queryParameters ??= new Dictionary<string, string>();
                queryParameters["token"] = Uri.EscapeDataString(request.Token);
            }

            if (request.EnableLogging.HasValue)
            {
                queryParameters ??= new Dictionary<string, string>();
                queryParameters["enable_logging"] = FormatBoolean(request.EnableLogging.Value);
            }

            using var response = await PostAsync(GetUrl(queryParameters: queryParameters), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<TResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Retrieve a previously generated transcript by its ID.
        /// </summary>
        /// <param name="transcriptionId">The unique ID of the transcript to retrieve.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="SpeechToTextResponse"/>.</returns>
        public Task<SpeechToTextResponse> GetTranscriptAsync(string transcriptionId, CancellationToken cancellationToken = default)
            => GetTranscriptAsync<SpeechToTextResponse>(transcriptionId, cancellationToken);

        /// <summary>
        /// Retrieve a previously generated multichannel transcript by its ID.
        /// </summary>
        /// <param name="transcriptionId">The unique ID of the transcript to retrieve.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="MultichannelSpeechToTextResponse"/>.</returns>
        public Task<MultichannelSpeechToTextResponse> GetMultichannelTranscriptAsync(string transcriptionId, CancellationToken cancellationToken = default)
            => GetTranscriptAsync<MultichannelSpeechToTextResponse>(transcriptionId, cancellationToken);

        /// <summary>
        /// Retrieve a previously generated transcript by its ID and deserialize into the requested response model.
        /// </summary>
        /// <typeparam name="TResponse">Expected response type (e.g. <see cref="SpeechToTextResponse"/> or <see cref="MultichannelSpeechToTextResponse"/>).</typeparam>
        /// <param name="transcriptionId">The unique ID of the transcript to retrieve.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>Deserialized <typeparamref name="TResponse"/>.</returns>
        public async Task<TResponse> GetTranscriptAsync<TResponse>(string transcriptionId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(transcriptionId))
            {
                throw new ArgumentException("Transcription ID cannot be null or whitespace.", nameof(transcriptionId));
            }

            using var response = await GetAsync(GetUrl($"/transcripts/{Uri.EscapeDataString(transcriptionId)}"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<TResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete a previously generated transcript by its ID.
        /// </summary>
        /// <param name="transcriptionId">The unique ID of the transcript to delete.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>True if the transcript was deleted successfully.</returns>
        public async Task<bool> DeleteTranscriptAsync(string transcriptionId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(transcriptionId))
            {
                throw new ArgumentException("Transcription ID cannot be null or whitespace.", nameof(transcriptionId));
            }

            using var response = await DeleteAsync(GetUrl($"/transcripts/{Uri.EscapeDataString(transcriptionId)}"), cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }

        private static string ResolveFileName(SpeechToTextRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.FileName))
            {
                return request.FileName;
            }

            if (request.AudioFile is FileStream fileStream && !string.IsNullOrWhiteSpace(fileStream.Name))
            {
                return Path.GetFileName(fileStream.Name);
            }

            return "audio.mp3";
        }

        private static string FormatBoolean(bool value) => value ? "true" : "false";

        private static void AddOptionalBoolean(MultipartFormDataContent content, string name, bool? value)
        {
            if (value.HasValue)
            {
                content.Add(new StringContent(FormatBoolean(value.Value)), name);
            }
        }

        private static void AddStringIfNotEmpty(MultipartFormDataContent content, string name, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                content.Add(new StringContent(value), name);
            }
        }

        private static void AddRepeatedStrings(MultipartFormDataContent content, string name, IReadOnlyList<string> values)
        {
            if (values is not { Count: > 0 })
            {
                return;
            }

            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    content.Add(new StringContent(value), name);
                }
            }
        }

        /// <summary>
        /// Creates a new Speech-to-Text WebSocket session.
        /// </summary>
        /// <param name="configuration"><see cref="SpeechToTextSessionConfiguration"/> options.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="SpeechToTextSession"/>.</returns>
        public async Task<SpeechToTextSession> CreateSpeechToTextSessionAsync(SpeechToTextSessionConfiguration configuration, CancellationToken cancellationToken = default)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            var endpoint = GetWebsocketUri("/realtime", configuration.ToQueryParams());
            var websocket = new WebSocket(endpoint, new Dictionary<string, string>
            {
                { "User-Agent", "ElevenLabs-DotNet" },
                { "xi-api-key", client.ElevenLabsAuthentication.ApiKey }
            });

            var session = new SpeechToTextSession(websocket, EnableDebug);
            var initializeSessionTcs = new TaskCompletionSource<bool>();

            try
            {
                session.OnEventReceived += OnEventReceived;
                session.OnError += OnError;

                await session.ConnectAsync(cancellationToken).ConfigureAwait(false);

                // Wait for the session to be established (receiving session_started)
                await initializeSessionTcs.Task.WithCancellation(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                session.OnError -= OnError;
                session.OnEventReceived -= OnEventReceived;
            }

            return session;

            void OnError(Exception e)
                => initializeSessionTcs.TrySetException(e);

            void OnEventReceived(IServerEvent @event)
            {
                try
                {
                    if (@event is SessionStarted)
                    {
                        initializeSessionTcs.TrySetResult(true);
                    }
                    else if (@event is SpeechToTextError error)
                    {
                        initializeSessionTcs.TrySetException(new Exception($"Server Error: {error.ErrorMessage}"));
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