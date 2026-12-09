// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Studio.Models;
using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Studio
{
    public partial class StudioEndpoint
    {
        /// <summary>
        /// Creates a new Studio project with an uploaded document file (<c>POST /v1/studio/projects</c>).
        /// </summary>
        public async Task<AddProjectResponseModel> CreateProjectWithFileAsync(
            string name,
            Stream? file = null,
            string fileName = "document.txt",
            string? defaultTitleVoiceId = null,
            string? defaultParagraphVoiceId = null,
            string? defaultModelId = null,
            string? fromUrl = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Project name is required.", nameof(name));
            }

            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(name), "name");

            if (!string.IsNullOrWhiteSpace(defaultTitleVoiceId))
            {
                content.Add(new StringContent(defaultTitleVoiceId), "default_title_voice_id");
            }

            if (!string.IsNullOrWhiteSpace(defaultParagraphVoiceId))
            {
                content.Add(new StringContent(defaultParagraphVoiceId), "default_paragraph_voice_id");
            }

            if (!string.IsNullOrWhiteSpace(defaultModelId))
            {
                content.Add(new StringContent(defaultModelId), "default_model_id");
            }

            if (!string.IsNullOrWhiteSpace(fromUrl))
            {
                content.Add(new StringContent(fromUrl), "from_url");
            }

            if (file != null)
            {
                await AppendFileToFormAsync(content, "from_document", file, string.IsNullOrWhiteSpace(fileName) ? "document.txt" : fileName, null, cancellationToken).ConfigureAwait(false);
            }

            return await AddProjectAsync(content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates an existing Studio project's content from a file stream (<c>POST /v1/studio/projects/{project_id}/content</c>).
        /// </summary>
        public async Task<EditProjectResponseModel> UpdateProjectContentWithFileAsync(
            string projectId,
            Stream? file = null,
            string fileName = "document.txt",
            string? fromUrl = null,
            bool? autoConvert = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new ArgumentException("Project ID is required.", nameof(projectId));
            }

            using var content = new MultipartFormDataContent();

            if (!string.IsNullOrWhiteSpace(fromUrl))
            {
                content.Add(new StringContent(fromUrl), "from_url");
            }

            if (autoConvert.HasValue)
            {
                content.Add(new StringContent(autoConvert.Value ? "true" : "false"), "auto_convert");
            }

            if (file != null)
            {
                await AppendFileToFormAsync(content, "from_document", file, string.IsNullOrWhiteSpace(fileName) ? "document.txt" : fileName, null, cancellationToken).ConfigureAwait(false);
            }

            return await EditProjectContentAsync(projectId, content, cancellationToken).ConfigureAwait(false);
        }
    }
}
