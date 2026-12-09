// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Represents a language target under a dubbing project.
    /// </summary>
    public sealed class DubbingLanguageResponse
    {
        /// <summary>
        /// Unique identifier of the language target.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("language_id")]
        public string LanguageId { get; private set; }

        /// <summary>
        /// Identifier of the parent dubbing project.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("project_id")]
        public string ProjectId { get; private set; }

        /// <summary>
        /// BCP-47 language tag this target is dubbed into.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("target_language")]
        public string TargetLanguage { get; private set; }

        /// <summary>
        /// Lifecycle status of the language target.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("status")]
        public DubbingLanguageStatus Status { get; private set; }

        /// <summary>
        /// Dubbing model this target is dubbed with, inherited from the parent project.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("model_id")]
        public string ModelId { get; private set; }

        /// <summary>
        /// Voice settings applied to speakers in this language, or null if defaults apply.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("voice_settings")]
        public DubbingVoiceSettings VoiceSettings { get; private set; }

        /// <summary>
        /// Signed output URLs; null until an output has been produced.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("outputs")]
        public DubbingLanguageOutputs Outputs { get; private set; }

        /// <summary>
        /// Monotonic counter incremented whenever this target's transcript changes.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("revision")]
        public int Revision { get; private set; }

        /// <summary>
        /// The revision the current dubbed output was generated from; lower than <see cref="Revision"/> when stale.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("output_revision")]
        public int? OutputRevision { get; private set; }

        /// <summary>
        /// Structured error details when <see cref="Status"/> is <see cref="DubbingLanguageStatus.Failed"/>.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("error")]
        public DubbingError Error { get; private set; }

        /// <summary>
        /// Non-fatal warnings raised while dubbing this language.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("warnings")]
        public IReadOnlyList<VoicesNotPermittedWarning> Warnings { get; private set; }

        /// <summary>
        /// When the language target was created.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("created_at")]
        public DateTimeOffset CreatedAt { get; private set; }

        /// <summary>
        /// When the language target was last updated.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("updated_at")]
        public DateTimeOffset UpdatedAt { get; private set; }

        /// <summary>
        /// Indicates whether the current output is stale relative to transcript edits.
        /// </summary>
        [JsonIgnore]
        public bool IsStale => Status == DubbingLanguageStatus.Stale || (OutputRevision.HasValue && OutputRevision.Value < Revision);

        public static implicit operator string(DubbingLanguageResponse response) => response?.LanguageId;
    }
}
