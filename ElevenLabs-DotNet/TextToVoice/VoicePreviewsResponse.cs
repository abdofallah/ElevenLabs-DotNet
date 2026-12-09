// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToVoice
{
    /// <summary>
    /// Response payload containing generated voice previews and the preview text used.
    /// </summary>
    public sealed class VoicePreviewsResponse
    {
        /// <summary>
        /// The generated voice previews.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("previews")]
        public IReadOnlyList<VoicePreview> Previews { get; private set; }

        /// <summary>
        /// The text used to preview the voices.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("text")]
        public string Text { get; private set; }
    }
}
