// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Request body for creating a language target via <c>POST /v1/dubbing/project/{project_id}/language</c>.
    /// </summary>
    public sealed class CreateDubbingLanguageRequest
    {
        public CreateDubbingLanguageRequest(
            string targetLanguage,
            DubbingVoiceSettings voiceSettings = null,
            IReadOnlyDictionary<string, string> translations = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(targetLanguage);
            TargetLanguage = targetLanguage;
            VoiceSettings = voiceSettings;
            Translations = translations;
        }

        /// <summary>
        /// BCP-47 language tag to dub the project into (for example, <c>fr</c> or <c>es-MX</c>).
        /// </summary>
        [JsonPropertyName("target_language")]
        public string TargetLanguage { get; }

        /// <summary>
        /// Optional voice settings applied to every speaker in this language.
        /// </summary>
        [JsonPropertyName("voice_settings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DubbingVoiceSettings VoiceSettings { get; }

        /// <summary>
        /// Enterprise only. Optional translations map from each source segment's <c>external_id</c> to its translated text.
        /// </summary>
        [JsonPropertyName("translations")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, string> Translations { get; }
    }
}
