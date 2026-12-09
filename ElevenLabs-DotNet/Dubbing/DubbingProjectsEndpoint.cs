// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Extensions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Access to the active ElevenLabs Dubbing Projects API (<c>/v1/dubbing/project</c>).
    /// </summary>
    public sealed class DubbingProjectsEndpoint : ElevenLabsBaseEndPoint
    {
        private static readonly Lazy<HttpClient> DefaultSignedUrlHttpClient = new(() => new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(15)
        }));

        private static readonly TimeSpan DefaultPollingInterval = TimeSpan.FromSeconds(5);
        private const int DefaultMaxRetries = 120;

        public DubbingProjectsEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "dubbing/project";

        /// <summary>
        /// Optional override for the clean <see cref="HttpClient"/> used to fetch external signed URLs (for testing).
        /// </summary>
        internal HttpClient SignedUrlHttpClient { get; set; }

        private HttpClient GetSignedUrlClient() => SignedUrlHttpClient ?? DefaultSignedUrlHttpClient.Value;

        #region Project Lifecycle (4 operations)

        /// <summary>
        /// Creates a new dubbing project (<c>POST /v1/dubbing/project</c>).
        /// Streams uploaded media directly using <see cref="StreamContent"/> without buffering into memory.
        /// </summary>
        /// <param name="request">Project creation parameters and media source.</param>
        /// <param name="cancellationToken">Optional <see cref="CancellationToken"/>.</param>
        /// <returns>The created <see cref="DubbingProjectResponse"/>.</returns>
        public async Task<DubbingProjectResponse> CreateProjectAsync(CreateDubbingProjectRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            try
            {
                using var payload = new MultipartFormDataContent();

                if (request.FileStream != null)
                {
                    Stream uploadStream = request.LeaveFileOpen
                        ? new NonClosingStream(request.FileStream)
                        : request.FileStream;
                    var fileContent = new StreamContent(uploadStream);
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue(request.FileMediaType);
                    payload.Add(fileContent, "file", request.FileName);
                }
                else if (request.SourceUrl != null)
                {
                    payload.Add(new StringContent(request.SourceUrl.ToString()), "source_url");
                }

                if (!string.IsNullOrWhiteSpace(request.Reference))
                {
                    payload.Add(new StringContent(request.Reference), "reference");
                }

                if (!string.IsNullOrWhiteSpace(request.SourceLanguage))
                {
                    payload.Add(new StringContent(request.SourceLanguage), "source_language");
                }

                if (!string.IsNullOrWhiteSpace(request.ModelId))
                {
                    payload.Add(new StringContent(request.ModelId), "model_id");
                }

                if (request.Keyterms != null)
                {
                    foreach (var term in request.Keyterms)
                    {
                        if (!string.IsNullOrWhiteSpace(term))
                        {
                            payload.Add(new StringContent(term), "keyterms");
                        }
                    }
                }

                if (request.WebhookIds != null)
                {
                    foreach (var webhookId in request.WebhookIds)
                    {
                        if (!string.IsNullOrWhiteSpace(webhookId))
                        {
                            payload.Add(new StringContent(webhookId), "webhook_ids");
                        }
                    }
                }

                if (!string.IsNullOrWhiteSpace(request.TargetLanguage))
                {
                    payload.Add(new StringContent(request.TargetLanguage), "target_language");
                }

                if (request.TranscriptStream != null)
                {
                    Stream transcriptStream = request.LeaveTranscriptOpen
                        ? new NonClosingStream(request.TranscriptStream)
                        : request.TranscriptStream;
                    var transcriptContent = new StreamContent(transcriptStream);
                    transcriptContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                    payload.Add(transcriptContent, "transcript", "transcript.json");
                }
                else if (!string.IsNullOrWhiteSpace(request.TranscriptJson))
                {
                    var transcriptContent = new StringContent(request.TranscriptJson, Encoding.UTF8, "application/json");
                    payload.Add(transcriptContent, "transcript", "transcript.json");
                }

                using var response = await PostAsync(GetUrl(), payload, cancellationToken).ConfigureAwait(false);
                return await response.DeserializeAsync<DubbingProjectResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                request.Dispose();
            }
        }

        /// <summary>
        /// Lists dubbing projects with optional cursor pagination, status filtering, and sort direction (<c>GET /v1/dubbing/project</c>).
        /// </summary>
        public async Task<DubbingProjectListResponse> ListProjectsAsync(DubbingProjectListQuery query = null, CancellationToken cancellationToken = default)
        {
            using var response = await GetAsync(GetUrl(queryParameters: query?.ToQueryParameters()), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingProjectListResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Gets a dubbing project by ID (<c>GET /v1/dubbing/project/{project_id}</c>).
        /// </summary>
        public async Task<DubbingProjectResponse> GetProjectAsync(string projectId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingProjectResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes a dubbing project (<c>DELETE /v1/dubbing/project/{project_id}</c>).
        /// </summary>
        public async Task<bool> DeleteProjectAsync(string projectId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            using var response = await DeleteAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}"), cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }

        #endregion Project Lifecycle

        #region Language Targets (4 operations)

        /// <summary>
        /// Creates a new language target under a dubbing project (<c>POST /v1/dubbing/project/{project_id}/language</c>).
        /// </summary>
        public async Task<DubbingLanguageResponse> CreateLanguageTargetAsync(string projectId, CreateDubbingLanguageRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentNullException.ThrowIfNull(request);

            using var content = CreateJsonContent(request);
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingLanguageResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Lists language targets for a dubbing project (<c>GET /v1/dubbing/project/{project_id}/language</c>).
        /// </summary>
        public async Task<DubbingLanguageListResponse> ListLanguageTargetsAsync(string projectId, DubbingLanguageListQuery query = null, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language", query?.ToQueryParameters()), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingLanguageListResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Gets a language target by ID (<c>GET /v1/dubbing/project/{project_id}/language/{language_id}</c>).
        /// </summary>
        public async Task<DubbingLanguageResponse> GetLanguageTargetAsync(string projectId, string languageId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);

            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language/{Uri.EscapeDataString(languageId)}"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingLanguageResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes a language target (<c>DELETE /v1/dubbing/project/{project_id}/language/{language_id}</c>).
        /// </summary>
        public async Task<bool> DeleteLanguageTargetAsync(string projectId, string languageId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);

            using var response = await DeleteAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language/{Uri.EscapeDataString(languageId)}"), cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }

        #endregion Language Targets

        #region Source Transcript (5 operations)

        /// <summary>
        /// Gets the source transcript for a dubbing project (<c>GET /v1/dubbing/project/{project_id}/transcript</c>).
        /// </summary>
        public async Task<DubbingSourceTranscriptResponse> GetSourceTranscriptAsync(string projectId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/transcript"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingSourceTranscriptResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Adds a new segment to a project's source transcript (<c>POST /v1/dubbing/project/{project_id}/transcript/segment</c>).
        /// </summary>
        public async Task<DubbingSourceSegmentUpdateResponse> AddSourceTranscriptSegmentAsync(string projectId, DubbingSegmentCreateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentNullException.ThrowIfNull(request);

            using var content = CreateJsonContent(request);
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/transcript/segment"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingSourceSegmentUpdateResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates a single segment in a project's source transcript (<c>PATCH /v1/dubbing/project/{project_id}/transcript/segment/{segment_id}</c>).
        /// </summary>
        public async Task<DubbingSourceSegmentUpdateResponse> UpdateSourceTranscriptSegmentAsync(string projectId, string segmentId, DubbingSegmentUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(segmentId);
            ArgumentNullException.ThrowIfNull(request);

            using var content = CreateJsonContent(request);
            using var response = await PatchAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/transcript/segment/{Uri.EscapeDataString(segmentId)}"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingSourceSegmentUpdateResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Deletes a segment from a project's source transcript (<c>DELETE /v1/dubbing/project/{project_id}/transcript/segment/{segment_id}</c>).
        /// </summary>
        public async Task<DubbingTranscriptRevisionResponse> DeleteSourceTranscriptSegmentAsync(string projectId, string segmentId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(segmentId);

            using var response = await DeleteAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/transcript/segment/{Uri.EscapeDataString(segmentId)}"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingTranscriptRevisionResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates multiple segments in a project's source transcript in bulk (<c>PATCH /v1/dubbing/project/{project_id}/transcript/segments</c>).
        /// </summary>
        public async Task<DubbingBulkSourceSegmentUpdateResponse> UpdateSourceTranscriptSegmentsAsync(string projectId, DubbingBulkSegmentUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentNullException.ThrowIfNull(request);

            using var content = CreateJsonContent(request);
            using var response = await PatchAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/transcript/segments"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingBulkSourceSegmentUpdateResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        #endregion Source Transcript

        #region Target Transcript (4 operations)

        /// <summary>
        /// Gets the translated transcript for a language target (<c>GET /v1/dubbing/project/{project_id}/language/{language_id}/transcript</c>).
        /// </summary>
        public async Task<DubbingTargetTranscriptResponse> GetTargetTranscriptAsync(string projectId, string languageId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);

            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language/{Uri.EscapeDataString(languageId)}/transcript"), cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingTargetTranscriptResponse>(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates a single segment in a language target's transcript (<c>PATCH /v1/dubbing/project/{project_id}/language/{language_id}/transcript/segment/{segment_id}</c>).
        /// </summary>
        public async Task<DubbingTargetSegmentUpdateResponse> UpdateTargetTranscriptSegmentAsync(string projectId, string languageId, string segmentId, DubbingTargetSegmentUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);
            ArgumentException.ThrowIfNullOrWhiteSpace(segmentId);
            ArgumentNullException.ThrowIfNull(request);

            using var content = CreateJsonContent(request);
            using var response = await PatchAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language/{Uri.EscapeDataString(languageId)}/transcript/segment/{Uri.EscapeDataString(segmentId)}"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingTargetSegmentUpdateResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates multiple segments in a language target's transcript in bulk (<c>PATCH /v1/dubbing/project/{project_id}/language/{language_id}/transcript/segments</c>).
        /// </summary>
        public async Task<DubbingBulkTargetSegmentUpdateResponse> UpdateTargetTranscriptSegmentsAsync(string projectId, string languageId, DubbingBulkTargetSegmentUpdateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);
            ArgumentNullException.ThrowIfNull(request);

            using var content = CreateJsonContent(request);
            using var response = await PatchAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language/{Uri.EscapeDataString(languageId)}/transcript/segments"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingBulkTargetSegmentUpdateResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Triggers regeneration of edited regions for a language target (<c>POST /v1/dubbing/project/{project_id}/language/{language_id}/transcript/regenerate</c>).
        /// </summary>
        public async Task<DubbingRegenerateResponse> RegenerateLanguageTargetAsync(string projectId, string languageId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);

            using var content = new StringContent("{}", Encoding.UTF8, "application/json");
            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/language/{Uri.EscapeDataString(languageId)}/transcript/regenerate"), content, cancellationToken).ConfigureAwait(false);
            return await response.DeserializeAsync<DubbingRegenerateResponse>(EnableDebug, content, cancellationToken).ConfigureAwait(false);
        }

        #endregion Target Transcript

        #region Polling Helpers

        /// <summary>
        /// Polls a dubbing project until it reaches <see cref="DubbingProjectStatus.Ready"/> or fails.
        /// </summary>
        public async Task<DubbingProjectResponse> WaitForProjectReadyAsync(
            string projectId,
            TimeSpan? pollingInterval = null,
            int? maxRetries = null,
            IProgress<DubbingProjectResponse> progress = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);

            var interval = pollingInterval ?? DefaultPollingInterval;
            var retries = maxRetries ?? DefaultMaxRetries;

            if (interval < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(pollingInterval), "Polling interval cannot be negative.");
            }

            if (retries <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries), "Max retries must be greater than zero.");
            }

            for (var attempt = 0; attempt < retries; attempt++)
            {
                var project = await GetProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
                progress?.Report(project);

                switch (project.Status)
                {
                    case DubbingProjectStatus.Ready:
                        return project;
                    case DubbingProjectStatus.Failed:
                        var errorDetails = project.Error != null
                            ? $"{project.Error.Code}: {project.Error.Message}"
                            : "Unknown error";
                        throw new InvalidOperationException($"Dubbing project '{projectId}' failed ({errorDetails}).");
                    case DubbingProjectStatus.Queued:
                    case DubbingProjectStatus.Preparing:
                    case DubbingProjectStatus.Processing:
                        if (attempt + 1 < retries)
                        {
                            await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
                        }

                        break;
                    default:
                        throw new InvalidOperationException($"Dubbing project '{projectId}' entered unexpected status '{project.Status}'.");
                }
            }

            throw new TimeoutException($"Timed out waiting for dubbing project '{projectId}' to become ready after {retries} attempts.");
        }

        /// <summary>
        /// Polls a dubbing language target until it reaches <see cref="DubbingLanguageStatus.Completed"/> or fails.
        /// </summary>
        public async Task<DubbingLanguageResponse> WaitForLanguageCompletedAsync(
            string projectId,
            string languageId,
            TimeSpan? pollingInterval = null,
            int? maxRetries = null,
            IProgress<DubbingLanguageResponse> progress = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
            ArgumentException.ThrowIfNullOrWhiteSpace(languageId);

            var interval = pollingInterval ?? DefaultPollingInterval;
            var retries = maxRetries ?? DefaultMaxRetries;

            if (interval < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(pollingInterval), "Polling interval cannot be negative.");
            }

            if (retries <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRetries), "Max retries must be greater than zero.");
            }

            for (var attempt = 0; attempt < retries; attempt++)
            {
                var language = await GetLanguageTargetAsync(projectId, languageId, cancellationToken).ConfigureAwait(false);
                progress?.Report(language);

                switch (language.Status)
                {
                    case DubbingLanguageStatus.Completed:
                        return language;
                    case DubbingLanguageStatus.Failed:
                        var errorDetails = language.Error != null
                            ? $"{language.Error.Code}: {language.Error.Message}"
                            : "Unknown error";
                        throw new InvalidOperationException($"Dubbing language target '{languageId}' for project '{projectId}' failed ({errorDetails}).");
                    case DubbingLanguageStatus.Stale:
                        throw new InvalidOperationException($"Dubbing language target '{languageId}' for project '{projectId}' is stale. Call RegenerateLanguageTargetAsync before waiting for completion.");
                    case DubbingLanguageStatus.Queued:
                    case DubbingLanguageStatus.Processing:
                        if (attempt + 1 < retries)
                        {
                            await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
                        }

                        break;
                    default:
                        throw new InvalidOperationException($"Dubbing language target '{languageId}' entered unexpected status '{language.Status}'.");
                }
            }

            throw new TimeoutException($"Timed out waiting for dubbing language target '{languageId}' for project '{projectId}' to complete after {retries} attempts.");
        }

        #endregion Polling Helpers

        #region Signed URL Download Helpers

        /// <summary>
        /// Streams bytes from a signed output URL without attaching <c>xi-api-key</c> or custom ElevenLabs headers.
        /// </summary>
        public async IAsyncEnumerable<byte[]> DownloadSignedUrlAsync(
            string signedUrl,
            int bufferSize = 8192,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var uri = ValidateSignedUrl(signedUrl);

            if (bufferSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bufferSize), "Buffer size must be greater than zero.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await GetSignedUrlClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var buffer = new byte[bufferSize];
            int bytesRead;

            while ((bytesRead = await responseStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                var chunk = new byte[bytesRead];
                Array.Copy(buffer, chunk, bytesRead);
                yield return chunk;
            }
        }

        /// <summary>
        /// Downloads a signed output URL directly into <paramref name="destination"/> without attaching <c>xi-api-key</c> or custom ElevenLabs headers.
        /// </summary>
        public async Task DownloadSignedUrlToStreamAsync(
            string signedUrl,
            Stream destination,
            CancellationToken cancellationToken = default)
        {
            var uri = ValidateSignedUrl(signedUrl);
            ArgumentNullException.ThrowIfNull(destination);

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await GetSignedUrlClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            await response.CheckResponseAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await responseStream.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Streams lossless FLAC audio from <see cref="DubbingLanguageOutputs.LosslessAudio"/> without sending <c>xi-api-key</c>.
        /// </summary>
        public IAsyncEnumerable<byte[]> DownloadLosslessAudioAsync(
            DubbingLanguageOutputs outputs,
            int bufferSize = 8192,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(outputs);

            if (string.IsNullOrWhiteSpace(outputs.LosslessAudio))
            {
                throw new InvalidOperationException("No signed lossless_audio URL is available in outputs.");
            }

            return DownloadSignedUrlAsync(outputs.LosslessAudio, bufferSize, cancellationToken);
        }

        /// <summary>
        /// Downloads lossless FLAC audio from <see cref="DubbingLanguageOutputs.LosslessAudio"/> directly into <paramref name="destination"/> without sending <c>xi-api-key</c>.
        /// </summary>
        public Task DownloadLosslessAudioToStreamAsync(
            DubbingLanguageOutputs outputs,
            Stream destination,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(outputs);

            if (string.IsNullOrWhiteSpace(outputs.LosslessAudio))
            {
                throw new InvalidOperationException("No signed lossless_audio URL is available in outputs.");
            }

            return DownloadSignedUrlToStreamAsync(outputs.LosslessAudio, destination, cancellationToken);
        }

        /// <summary>
        /// Downloads WebVTT subtitles text from <see cref="DubbingLanguageOutputs.Subtitles"/> without sending <c>xi-api-key</c>.
        /// </summary>
        public async Task<string> DownloadSubtitlesAsync(
            DubbingLanguageOutputs outputs,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(outputs);

            if (string.IsNullOrWhiteSpace(outputs.Subtitles))
            {
                throw new InvalidOperationException("No signed subtitles URL is available in outputs.");
            }

            var uri = ValidateSignedUrl(outputs.Subtitles);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await GetSignedUrlClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            return await response.ReadAsStringAsync(EnableDebug, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Downloads WebVTT subtitles from <see cref="DubbingLanguageOutputs.Subtitles"/> directly into <paramref name="destination"/> without sending <c>xi-api-key</c>.
        /// </summary>
        public Task DownloadSubtitlesToStreamAsync(
            DubbingLanguageOutputs outputs,
            Stream destination,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(outputs);

            if (string.IsNullOrWhiteSpace(outputs.Subtitles))
            {
                throw new InvalidOperationException("No signed subtitles URL is available in outputs.");
            }

            return DownloadSignedUrlToStreamAsync(outputs.Subtitles, destination, cancellationToken);
        }

        #endregion Signed URL Download Helpers

        private static StringContent CreateJsonContent<T>(T value)
            => new(JsonSerializer.Serialize(value, ElevenLabsClient.JsonSerializationOptions), Encoding.UTF8, "application/json");

        private static Uri ValidateSignedUrl(string signedUrl)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(signedUrl);

            if (!Uri.TryCreate(signedUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("Signed URL must be an absolute HTTP or HTTPS URI.", nameof(signedUrl));
            }

            return uri;
        }

        private sealed class NonClosingStream : Stream
        {
            private readonly Stream inner;

            public NonClosingStream(Stream inner) => this.inner = inner;

            public override bool CanRead => inner.CanRead;
            public override bool CanSeek => inner.CanSeek;
            public override bool CanWrite => inner.CanWrite;
            public override long Length => inner.Length;
            public override long Position { get => inner.Position; set => inner.Position = value; }
            public override void Flush() => inner.Flush();
            public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => inner.ReadAsync(buffer, cancellationToken);
            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => inner.ReadAsync(buffer, offset, count, cancellationToken);
            public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
            public override void SetLength(long value) => inner.SetLength(value);
            public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
            protected override void Dispose(bool disposing) { /* intentionally leave inner stream open */ }
        }
    }
}
