// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.ForcedAlignment
{
    /// <summary>
    /// Access to the ElevenLabs Forced Alignment API (<c>/v1/forced-alignment</c>).
    /// </summary>
    public sealed class ForcedAlignmentEndpoint : ElevenLabsBaseEndPoint
    {
        public ForcedAlignmentEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "forced-alignment";

        /// <summary>
        /// Force-aligns an audio file with a transcript (<c>POST /v1/forced-alignment</c>).
        /// </summary>
        public async Task<ForcedAlignmentResponse> CreateForcedAlignmentAsync(ForcedAlignmentRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (request.File == null)
            {
                throw new ArgumentException("Audio file stream is required.", nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.Text))
            {
                throw new ArgumentException("Transcript text is required.", nameof(request));
            }

            using var content = new MultipartFormDataContent();
            var fileName = string.IsNullOrWhiteSpace(request.FileName) ? "audio.mp3" : request.FileName;
            await AppendFileToFormAsync(content, "file", request.File, fileName, null, cancellationToken).ConfigureAwait(false);
            content.Add(new StringContent(request.Text), "text");

            using var response = await PostAsync(GetUrl(), content, cancellationToken).ConfigureAwait(false);
            return await DeserializeAsync<ForcedAlignmentResponse>(response, content, cancellationToken).ConfigureAwait(false);
        }
    }
}
