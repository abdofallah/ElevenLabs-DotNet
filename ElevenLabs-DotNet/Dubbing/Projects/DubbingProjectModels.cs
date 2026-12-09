// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Structured error details returned when a dubbing project or language target fails.
    /// </summary>
    public sealed class DubbingError
    {
        /// <summary>
        /// Stable identifier for the failure, safe to branch on.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("code")]
        public string Code { get; private set; }

        /// <summary>
        /// Human-readable description of the failure.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("message")]
        public string Message { get; private set; }

        /// <summary>
        /// Whether resubmitting the same input could succeed.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("retryable")]
        public bool Retryable { get; private set; }
    }

    /// <summary>
    /// Non-fatal warning raised when one or more speakers' voices were not permitted for cloning.
    /// </summary>
    public sealed class VoicesNotPermittedWarning
    {
        /// <summary>
        /// Warning type identifier (e.g., <c>voices_not_permitted</c>).
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("type")]
        public string Type { get; private set; }

        /// <summary>
        /// Speakers whose voices were not permitted for cloning.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("speaker_ids")]
        public IReadOnlyList<string> SpeakerIds { get; private set; }

        /// <summary>
        /// Human-readable description of the warning.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("message")]
        public string Message { get; private set; }
    }

    /// <summary>
    /// Metadata about the source media of a dubbing project.
    /// </summary>
    public sealed class DubbingSourceMediaInfo
    {
        /// <summary>
        /// Original filename of the uploaded source media, or null for URL sources.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("filename")]
        public string Filename { get; private set; }

        /// <summary>
        /// Duration of the source media in seconds.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("duration_s")]
        public double? DurationSeconds { get; private set; }

        /// <summary>
        /// Whether the source media contains a video stream.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("has_video")]
        public bool? HasVideo { get; private set; }

        /// <summary>
        /// MIME type of the uploaded source media, or null for URL sources.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("mime_type")]
        public string MimeType { get; private set; }
    }

    /// <summary>
    /// Voice settings applied to speakers in a dubbing language target.
    /// </summary>
    public sealed class DubbingVoiceSettings
    {
        public DubbingVoiceSettings() { }

        [JsonConstructor]
        public DubbingVoiceSettings(int cloningStrength = 7)
        {
            if (cloningStrength is < 0 or > 10)
            {
                throw new ArgumentOutOfRangeException(nameof(cloningStrength), "Cloning strength must be between 0 and 10.");
            }

            CloningStrength = cloningStrength;
        }

        /// <summary>
        /// How strongly the dubbed speakers clone the source voices, from 0 to 10 (default 7).
        /// </summary>
        [JsonPropertyName("cloning_strength")]
        public int CloningStrength { get; set; } = 7;
    }

    /// <summary>
    /// Signed output URLs produced for a dubbed language target.
    /// </summary>
    public sealed class DubbingLanguageOutputs
    {
        /// <summary>
        /// Signed URL for the dubbed lossless audio track in FLAC format.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("lossless_audio")]
        public string LosslessAudio { get; private set; }

        /// <summary>
        /// Signed URL for the translated lines as WebVTT subtitles.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("subtitles")]
        public string Subtitles { get; private set; }
    }
}
