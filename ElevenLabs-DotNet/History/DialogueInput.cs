// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.History
{
    public sealed class DialogueInput
    {
        [JsonInclude]
        [JsonPropertyName("text")]
        public string Text { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_id")]
        public string VoiceId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_name")]
        public string VoiceName { get; private set; }
    }
}
