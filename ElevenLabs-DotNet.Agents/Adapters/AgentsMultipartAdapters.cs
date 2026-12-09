// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Agents.Models;
using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElevenLabs.Agents
{
    public partial class AgentsEndpoint
    {
        /// <summary>
        /// Uploads an avatar image for an agent (<c>POST /v1/convai/agents/{agent_id}/avatar</c>).
        /// </summary>
        public async Task<PostAgentAvatarResponseModel> UploadAgentAvatarAsync(
            string agentId,
            Stream avatarFile,
            string fileName = "avatar.png",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(agentId))
            {
                throw new ArgumentException("Agent ID is required.", nameof(agentId));
            }

            ArgumentNullException.ThrowIfNull(avatarFile);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "avatar_file", avatarFile, string.IsNullOrWhiteSpace(fileName) ? "avatar.png" : fileName, null, cancellationToken).ConfigureAwait(false);
            return await PostAgentAvatarRouteAsync(agentId, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Uploads hold audio for an agent (<c>POST /v1/convai/agents/{agent_id}/hold-audio</c>).
        /// </summary>
        public async Task<PostAgentHoldAudioResponseModel> UploadAgentHoldAudioAsync(
            string agentId,
            Stream audioFile,
            string fileName = "hold.mp3",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(agentId))
            {
                throw new ArgumentException("Agent ID is required.", nameof(agentId));
            }

            ArgumentNullException.ThrowIfNull(audioFile);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "file", audioFile, string.IsNullOrWhiteSpace(fileName) ? "hold.mp3" : fileName, null, cancellationToken).ConfigureAwait(false);
            return await PostAgentHoldAudioRouteAsync(agentId, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Uploads a file attachment to a conversation (<c>POST /v1/convai/conversations/{conversation_id}/files</c>).
        /// </summary>
        public async Task<ConvAIFileUploadResponseModel> UploadConversationFileAsync(
            string conversationId,
            Stream file,
            string fileName = "attachment.bin",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(conversationId))
            {
                throw new ArgumentException("Conversation ID is required.", nameof(conversationId));
            }

            ArgumentNullException.ThrowIfNull(file);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "file", file, string.IsNullOrWhiteSpace(fileName) ? "attachment.bin" : fileName, null, cancellationToken).ConfigureAwait(false);
            return await UploadFileRouteAsync(conversationId, content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Creates a knowledge base document from a file stream (<c>POST /v1/convai/knowledge-base/file</c>).
        /// </summary>
        public async Task<AddKnowledgeBaseResponseModel> CreateKnowledgeBaseFileDocumentAsync(
            Stream file,
            string fileName = "document.txt",
            string? name = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "file", file, string.IsNullOrWhiteSpace(fileName) ? "document.txt" : fileName, null, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(name))
            {
                content.Add(new StringContent(name), "name");
            }

            return await CreateFileDocumentRouteAsync(content, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Updates an existing knowledge base document from a file stream (<c>PATCH /v1/convai/knowledge-base/{documentation_id}/update-file</c>).
        /// </summary>
        public async Task<JsonElement> UpdateKnowledgeBaseFileDocumentAsync(
            string documentationId,
            Stream file,
            string fileName = "document.txt",
            string? name = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(documentationId))
            {
                throw new ArgumentException("Documentation ID is required.", nameof(documentationId));
            }

            ArgumentNullException.ThrowIfNull(file);

            using var content = new MultipartFormDataContent();
            await AppendFileToFormAsync(content, "file", file, string.IsNullOrWhiteSpace(fileName) ? "document.txt" : fileName, null, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(name))
            {
                content.Add(new StringContent(name), "name");
            }

            return await UpdateFileDocumentRouteAsync(documentationId, content, cancellationToken).ConfigureAwait(false);
        }
    }
}
