// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.AudioIsolation
{
    /// <summary>
    /// Access to the Audio Isolation API for removing background noise from audio and managing isolation history.
    /// </summary>
    public sealed class AudioIsolationEndpoint : ElevenLabsBaseEndPoint
    {
        public AudioIsolationEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "audio-isolation";

        /// <summary>
        /// Removes background noise from audio.
        /// When <paramref name="partialClipCallback"/> is provided, uses the streaming endpoint (<c>POST /v1/audio-isolation/stream</c>);
        /// otherwise uses the standard endpoint (<c>POST /v1/audio-isolation</c>).
        /// </summary>
        /// <param name="request"><see cref="AudioIsolationRequest"/>.</param>
        /// <param name="partialClipCallback">Optional callback invoked as partial <see cref="GeneratedClip"/> audio chunks arrive.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="GeneratedClip"/> containing the isolated speech audio.</returns>
        public Task<GeneratedClip> IsolateAudioAsync(
            AudioIsolationRequest request,
            Func<GeneratedClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
            => IsolateInternalAsync(request, stream: partialClipCallback != null, partialClipCallback, cancellationToken);

        /// <summary>
        /// Removes background noise from audio and streams the resulting audio using <c>POST /v1/audio-isolation/stream</c>.
        /// </summary>
        /// <param name="request"><see cref="AudioIsolationRequest"/>.</param>
        /// <param name="partialClipCallback">Optional callback invoked as partial <see cref="GeneratedClip"/> audio chunks arrive.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="GeneratedClip"/> containing the complete isolated speech audio.</returns>
        public Task<GeneratedClip> StreamIsolateAudioAsync(
            AudioIsolationRequest request,
            Func<GeneratedClip, Task> partialClipCallback = null,
            CancellationToken cancellationToken = default)
            => IsolateInternalAsync(request, stream: true, partialClipCallback, cancellationToken);

        /// <summary>
        /// Gets paginated audio isolation history items (<c>GET /v1/audio-isolation/history</c>).
        /// </summary>
        /// <param name="pageSize">Optional number of items per page (1-1000, default 100).</param>
        /// <param name="page">Optional 1-based page number (default 1).</param>
        /// <param name="search">Optional search filter string.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><see cref="AudioIsolationHistoryResponse"/>.</returns>
        public async Task<AudioIsolationHistoryResponse> GetHistoryAsync(
            int? pageSize = null,
            int? page = null,
            string search = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new Dictionary<string, string>();

            if (pageSize.HasValue)
            {
                parameters.Add("page_size", pageSize.Value.ToString());
            }

            if (page.HasValue)
            {
                parameters.Add("page", page.Value.ToString());
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                parameters.Add("search", Uri.EscapeDataString(search));
            }

            using var response = await GetAsync(GetUrl("/history", parameters), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<AudioIsolationHistoryResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes an audio isolation history item by ID (<c>DELETE /v1/audio-isolation/history/{history_item_id}</c>).
        /// </summary>
        /// <param name="historyItemId">The history item ID to delete.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns><c>true</c> if the history item was successfully deleted.</returns>
        public async Task<bool> DeleteHistoryItemAsync(string historyItemId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(historyItemId))
            {
                throw new ArgumentNullException(nameof(historyItemId));
            }

            using var response = await DeleteAsync(GetUrl($"/history/{Uri.EscapeDataString(historyItemId)}"), cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }

        private async Task<GeneratedClip> IsolateInternalAsync(
            AudioIsolationRequest request,
            bool stream,
            Func<GeneratedClip, Task> partialClipCallback,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var content = new MultipartFormDataContent();
            await content.AppendFileToFormAsync("audio", request.AudioStream, request.FileName, cancellationToken: cancellationToken).ConfigureAwait(false);

            if (request.FileFormat.HasValue)
            {
                content.Add(new StringContent(request.FileFormat.Value.ToApiString()), "file_format");
            }

            if (!stream && !string.IsNullOrWhiteSpace(request.PreviewBase64))
            {
                content.Add(new StringContent(request.PreviewBase64), "preview_b64");
            }

            var endpoint = stream ? "/stream" : string.Empty;

            using var postRequest = new HttpRequestMessage(HttpMethod.Post, GetUrl(endpoint))
            {
                Content = content
            };

            using var response = stream
                ? await ServerSentEventStreamAsync(postRequest, cancellationToken).ConfigureAwait(false)
                : await SendAsync(postRequest, cancellationToken).ConfigureAwait(false);

            await response.CheckResponseAsync(EnableDebug, content, cancellationToken).ConfigureAwait(false);
            var clipId = response.GetHistoryItemId() ?? Guid.NewGuid().ToString();

            var audioBytes = await response.ReadAudioStreamAsync(
                partialClipCallback == null
                    ? null
                    : chunk => partialClipCallback(new GeneratedClip(clipId, request.FileName, chunk)),
                cancellationToken).ConfigureAwait(false);

            return new GeneratedClip(clipId, request.FileName, audioBytes);
        }
    }
}
