// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.AudioNative
{
    /// <summary>
    /// Access to the ElevenLabs Audio Native API (<c>/v1/audio-native</c>).
    /// </summary>
    public sealed class AudioNativeEndpoint : ElevenLabsBaseEndPoint
    {
        public AudioNativeEndpoint(ElevenLabsClient client) : base(client) { }

        protected override string Root => "audio-native";

        /// <summary>
        /// Creates an Audio Native enabled project (<c>POST /v1/audio-native</c>).
        /// </summary>
        public async Task<AudioNativeCreateProjectResponse> CreateProjectAsync(CreateAudioNativeProjectRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new ArgumentException("Project name is required.", nameof(request));
            }

            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(request.Name), "name");

            if (!string.IsNullOrWhiteSpace(request.Author))
            {
                content.Add(new StringContent(request.Author), "author");
            }

            if (!string.IsNullOrWhiteSpace(request.Title))
            {
                content.Add(new StringContent(request.Title), "title");
            }

            if (!string.IsNullOrWhiteSpace(request.TextColor))
            {
                content.Add(new StringContent(request.TextColor), "text_color");
            }

            if (!string.IsNullOrWhiteSpace(request.BackgroundColor))
            {
                content.Add(new StringContent(request.BackgroundColor), "background_color");
            }

            if (!string.IsNullOrWhiteSpace(request.VoiceId))
            {
                content.Add(new StringContent(request.VoiceId), "voice_id");
            }

            if (!string.IsNullOrWhiteSpace(request.ModelId))
            {
                content.Add(new StringContent(request.ModelId), "model_id");
            }

            if (request.AutoConvert.HasValue)
            {
                content.Add(new StringContent(request.AutoConvert.Value ? "true" : "false"), "auto_convert");
            }

            if (!string.IsNullOrWhiteSpace(request.ApplyTextNormalization))
            {
                content.Add(new StringContent(request.ApplyTextNormalization), "apply_text_normalization");
            }

            if (request.PronunciationDictionaryLocators != null)
            {
                foreach (var locator in request.PronunciationDictionaryLocators)
                {
                    var serialized = JsonSerializer.Serialize(locator, JsonSerializationOptions);
                    content.Add(new StringContent(serialized), "pronunciation_dictionary_locators");
                }
            }

            if (request.File != null)
            {
                var fileName = string.IsNullOrWhiteSpace(request.FileName) ? "content.html" : request.FileName;
                await AppendFileToFormAsync(content, "file", request.File, fileName, null, cancellationToken).ConfigureAwait(false);
            }

            using var response = await PostAsync(GetUrl(), content, cancellationToken).ConfigureAwait(false);
            return await DeserializeAsync<AudioNativeCreateProjectResponse>(response, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Finds an Audio Native project matching the provided URL and updates its content (<c>POST /v1/audio-native/content</c>).
        /// </summary>
        public async Task<AudioNativeEditContentResponse> UpdateContentFromUrlAsync(AudioNativeUpdateContentFromUrlRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var content = CreateJsonContent(request);
            using var response = await PostAsync(GetUrl("/content"), content, cancellationToken).ConfigureAwait(false);
            return await DeserializeAsync<AudioNativeEditContentResponse>(response, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates content for the specified Audio Native project (<c>POST /v1/audio-native/{project_id}/content</c>).
        /// </summary>
        public async Task<AudioNativeEditContentResponse> UpdateProjectContentAsync(string projectId, AudioNativeUpdateProjectContentRequest request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException("Project ID is required.", nameof(projectId));
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            using var content = new MultipartFormDataContent();

            if (request.AutoConvert.HasValue)
            {
                content.Add(new StringContent(request.AutoConvert.Value ? "true" : "false"), "auto_convert");
            }

            if (request.AutoPublish.HasValue)
            {
                content.Add(new StringContent(request.AutoPublish.Value ? "true" : "false"), "auto_publish");
            }

            if (request.File != null)
            {
                var fileName = string.IsNullOrWhiteSpace(request.FileName) ? "content.html" : request.FileName;
                await AppendFileToFormAsync(content, "file", request.File, fileName, null, cancellationToken).ConfigureAwait(false);
            }

            using var response = await PostAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/content"), content, cancellationToken).ConfigureAwait(false);
            return await DeserializeAsync<AudioNativeEditContentResponse>(response, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Gets player settings for the specified Audio Native project (<c>GET /v1/audio-native/{project_id}/settings</c>).
        /// </summary>
        public async Task<AudioNativeProjectSettingsResponse> GetProjectSettingsAsync(string projectId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException("Project ID is required.", nameof(projectId));
            }

            using var response = await GetAsync(GetUrl($"/{Uri.EscapeDataString(projectId)}/settings"), cancellationToken).ConfigureAwait(false);
            return await DeserializeAsync<AudioNativeProjectSettingsResponse>(response, cancellationToken).ConfigureAwait(false);
        }
    }
}
