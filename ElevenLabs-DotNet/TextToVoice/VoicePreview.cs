// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToVoice
{
    /// <summary>
    /// Represents a single generated voice preview returned by the text-to-voice design or remix endpoints.
    /// </summary>
    public sealed class VoicePreview
    {
        /// <summary>
        /// The base64-encoded audio of the preview.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("audio_base_64")]
        public string AudioBase64 { get; private set; }

        /// <summary>
        /// The ID of the generated voice. Use this to stream or save the preview as a permanent voice.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("generated_voice_id")]
        public string GeneratedVoiceId { get; private set; }

        /// <summary>
        /// The media type of the preview (for example, <c>audio/mpeg</c>).
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("media_type")]
        public string MediaType { get; private set; }

        /// <summary>
        /// The duration of the preview in seconds.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("duration_secs")]
        public double DurationSecs { get; private set; }

        /// <summary>
        /// The language of the preview, if detected or specified.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("language")]
        public string Language { get; private set; }

        /// <summary>
        /// Decodes <see cref="AudioBase64"/> into raw audio bytes.
        /// </summary>
        /// <returns>The decoded audio bytes, or an empty array when <see cref="AudioBase64"/> is null or empty.</returns>
        public byte[] GetAudioBytes()
            => string.IsNullOrEmpty(AudioBase64)
                ? Array.Empty<byte>()
                : Convert.FromBase64String(AudioBase64);
    }
}
