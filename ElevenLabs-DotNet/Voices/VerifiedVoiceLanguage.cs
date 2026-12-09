// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class VerifiedVoiceLanguage
    {
        [JsonInclude]
        [JsonPropertyName("language")]
        public string Language { get; private set; }

        [JsonInclude]
        [JsonPropertyName("model_id")]
        public string ModelId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("accent")]
        public string Accent { get; private set; }

        [JsonInclude]
        [JsonPropertyName("locale")]
        public string Locale { get; private set; }

        [JsonInclude]
        [JsonPropertyName("preview_url")]
        public string PreviewUrl { get; private set; }
    }
}
