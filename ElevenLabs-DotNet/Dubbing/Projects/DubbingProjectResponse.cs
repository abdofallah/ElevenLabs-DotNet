// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Represents a dubbing project returned by <c>/v1/dubbing/project</c>.
    /// </summary>
    public sealed class DubbingProjectResponse
    {
        /// <summary>
        /// Unique identifier of the dubbing project.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("project_id")]
        public string ProjectId { get; private set; }

        /// <summary>
        /// Lifecycle status of the project.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("status")]
        public DubbingProjectStatus Status { get; private set; }

        /// <summary>
        /// Free-form reference string supplied when creating the project, if any.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("reference")]
        public string Reference { get; private set; }

        /// <summary>
        /// BCP-47 language tag of the source media, or null if auto-detected.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("source_language")]
        public string SourceLanguage { get; private set; }

        /// <summary>
        /// Dubbing model used for language targets of this project.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("model_id")]
        public string ModelId { get; private set; }

        /// <summary>
        /// Source media metadata, populated once the source has been fetched and decoded.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("media")]
        public DubbingSourceMediaInfo Media { get; private set; }

        /// <summary>
        /// Identifiers of the language targets under this project.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("language_ids")]
        public IReadOnlyList<string> LanguageIds { get; private set; }

        /// <summary>
        /// IDs of workspace webhooks notified as this project and its languages progress.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("webhook_ids")]
        public IReadOnlyList<string> WebhookIds { get; private set; }

        /// <summary>
        /// Monotonic counter incremented whenever the source transcript is edited.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }

        /// <summary>
        /// Structured error details when <see cref="Status"/> is <see cref="DubbingProjectStatus.Failed"/>.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("error")]
        public DubbingError Error { get; private set; }

        /// <summary>
        /// Non-fatal warnings raised while preparing the source.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("warnings")]
        public IReadOnlyList<VoicesNotPermittedWarning> Warnings { get; private set; }

        /// <summary>
        /// When the project was created.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("created_at")]
        public DateTimeOffset CreatedAt { get; private set; }

        /// <summary>
        /// When the project was last updated.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("updated_at")]
        public DateTimeOffset UpdatedAt { get; private set; }

        public static implicit operator string(DubbingProjectResponse response) => response?.ProjectId;
    }
}
