// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.SoundGeneration
{
    public sealed class SoundGenerationEndpoint : ElevenLabsBaseEndPoint
    {
        public SoundGenerationEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "sound-generation";

        /// <summary>
        /// Converts text into sounds &amp; uses the most advanced AI audio model ever.
        /// Create sound effects for your videos, voice-overs or video games.
        /// </summary>
        /// <param name="request"><see cref="SoundGenerationRequest"/>.</param>
        /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
        /// <returns><see cref="GeneratedClip"/>.</returns>
        public Task<GeneratedClip> GenerateSoundAsync(SoundGenerationRequest request, CancellationToken cancellationToken)
            => GenerateSoundAsync(request, outputFormat: null, enableLogging: null, cancellationToken);

        /// <summary>
        /// Converts text into sounds &amp; uses the most advanced AI audio model ever.
        /// Create sound effects for your videos, voice-overs or video games.
        /// </summary>
        /// <param name="request"><see cref="SoundGenerationRequest"/>.</param>
        /// <param name="outputFormat">Optional, output format of the generated audio.</param>
        /// <param name="enableLogging">
        /// Optional, when set to false zero retention mode will be used for the request.
        /// Zero retention mode may only be used by enterprise customers.
        /// </param>
        /// <param name="cancellationToken">Optional, <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="GeneratedClip"/>.</returns>
        public async Task<GeneratedClip> GenerateSoundAsync(
            SoundGenerationRequest request,
            OutputFormat? outputFormat = null,
            bool? enableLogging = null,
            CancellationToken cancellationToken = default)
        {
            Dictionary<string, string> parameters = null;

            if (outputFormat.HasValue || enableLogging.HasValue)
            {
                parameters = new Dictionary<string, string>();

                if (outputFormat.HasValue)
                {
                    parameters.Add("output_format", outputFormat.Value.ToString().ToLowerInvariant());
                }

                if (enableLogging.HasValue)
                {
                    parameters.Add("enable_logging", enableLogging.Value ? "true" : "false");
                }
            }

            using var payload = JsonSerializer.Serialize(request, ElevenLabsClient.JsonSerializationOptions).ToJsonStringContent();
            using var response = await PostAsync(GetUrl(queryParameters: parameters), payload, cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, payload, cancellationToken).ConfigureAwait(false);
            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using var memoryStream = new MemoryStream();
            await responseStream.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
            return new GeneratedClip(Guid.NewGuid().ToString(), request.Text, memoryStream.ToArray());
        }
    }
}