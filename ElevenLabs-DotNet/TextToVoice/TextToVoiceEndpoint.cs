// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using ElevenLabs.Voices;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.TextToVoice
{
    /// <summary>
    /// Access to prompt-based voice design, voice remixing, preview streaming, and saving designed voices.
    /// </summary>
    public sealed class TextToVoiceEndpoint : ElevenLabsBaseEndPoint
    {
        private const string OutputFormatParameter = "output_format";

        public TextToVoiceEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "text-to-voice";

        /// <summary>
        /// Design a voice via a prompt and return generated voice previews.
        /// </summary>
        /// <param name="request"><see cref="VoiceDesignRequest"/>.</param>
        /// <param name="outputFormat">Optional, <see cref="OutputFormat"/> of the generated audio.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoicePreviewsResponse"/>.</returns>
        public async Task<VoicePreviewsResponse> DesignVoiceAsync(
            VoiceDesignRequest request,
            OutputFormat? outputFormat = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            var parameters = BuildOutputFormatQueryParameters(outputFormat);
            using var response = await PostAsync(GetUrl("/design", parameters), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<VoicePreviewsResponse>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a permanent <see cref="Voice"/> from a generated voice preview.
        /// </summary>
        /// <param name="request"><see cref="CreateVoiceRequest"/>.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="Voice"/>.</returns>
        public async Task<Voice> CreateVoiceAsync(
            CreateVoiceRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl(), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<Voice>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Remix an existing voice based on a prompt and return generated voice previews.
        /// </summary>
        /// <param name="voiceId">The ID of the existing voice to remix.</param>
        /// <param name="request"><see cref="VoiceRemixRequest"/>.</param>
        /// <param name="outputFormat">Optional, <see cref="OutputFormat"/> of the generated audio.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="VoicePreviewsResponse"/>.</returns>
        public async Task<VoicePreviewsResponse> RemixVoiceAsync(
            string voiceId,
            VoiceRemixRequest request,
            OutputFormat? outputFormat = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(voiceId);
            ArgumentNullException.ThrowIfNull(request);
            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            var parameters = BuildOutputFormatQueryParameters(outputFormat);
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(voiceId)}/remix", parameters), payload, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<VoicePreviewsResponse>(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Streams a generated voice preview as <c>audio/mpeg</c> by its generated voice ID.
        /// </summary>
        /// <param name="generatedVoiceId">The <c>generated_voice_id</c> to stream.</param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns>A readable <see cref="Stream"/> containing the <c>audio/mpeg</c> preview audio.</returns>
        public async Task<Stream> StreamVoicePreviewAsync(
            string generatedVoiceId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(generatedVoiceId);
            var response = await GetServerSentEventStreamAsync(GetUrl($"/{Uri.EscapeDataString(generatedVoiceId)}/stream"), cancellationToken).ConfigureAwait(false);

            try
            {
                if (!response.IsSuccessStatusCode)
                {
                    await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
                }

                var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                return new HttpResponseStream(response, contentStream);
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }

        private static Dictionary<string, string> BuildOutputFormatQueryParameters(OutputFormat? outputFormat)
            => outputFormat.HasValue
                ? new Dictionary<string, string>
                {
                    { OutputFormatParameter, outputFormat.Value.ToString().ToLowerInvariant() }
                }
                : null;

        private sealed class HttpResponseStream : Stream
        {
            private readonly HttpResponseMessage response;
            private readonly Stream innerStream;

            public HttpResponseStream(HttpResponseMessage response, Stream innerStream)
            {
                this.response = response;
                this.innerStream = innerStream;
            }

            public override bool CanRead => innerStream.CanRead;
            public override bool CanSeek => innerStream.CanSeek;
            public override bool CanWrite => innerStream.CanWrite;
            public override long Length => innerStream.Length;

            public override long Position
            {
                get => innerStream.Position;
                set => innerStream.Position = value;
            }

            public override void Flush() => innerStream.Flush();
            public override Task FlushAsync(CancellationToken cancellationToken) => innerStream.FlushAsync(cancellationToken);
            public override int Read(byte[] buffer, int offset, int count) => innerStream.Read(buffer, offset, count);
            public override int Read(Span<byte> buffer) => innerStream.Read(buffer);
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
                => innerStream.ReadAsync(buffer, offset, count, cancellationToken);
            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
                => innerStream.ReadAsync(buffer, cancellationToken);
            public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
                => innerStream.CopyToAsync(destination, bufferSize, cancellationToken);
            public override long Seek(long offset, SeekOrigin origin) => innerStream.Seek(offset, origin);
            public override void SetLength(long value) => innerStream.SetLength(value);
            public override void Write(byte[] buffer, int offset, int count) => innerStream.Write(buffer, offset, count);

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    innerStream.Dispose();
                    response.Dispose();
                }

                base.Dispose(disposing);
            }

            public override async ValueTask DisposeAsync()
            {
                await innerStream.DisposeAsync().ConfigureAwait(false);
                response.Dispose();
                await base.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}
