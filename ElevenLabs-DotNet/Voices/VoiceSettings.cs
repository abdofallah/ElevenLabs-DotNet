// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class VoiceSettings
    {
        public VoiceSettings() { }

        [JsonConstructor]
        public VoiceSettings(
            float? stability = 0.5f,
            float? similarityBoost = 0.75f,
            float? style = 0.0f,
            bool? speakerBoost = true,
            float? speed = 1f,
            float? cloneStrength = null)
        {
            Stability = stability;
            SimilarityBoost = similarityBoost;
            Style = style;
            SpeakerBoost = speakerBoost;
            Speed = speed;
            CloneStrength = cloneStrength;
        }

        [JsonPropertyName("stability")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? Stability { get; set; } = 0.5f;

        [JsonPropertyName("similarity_boost")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? SimilarityBoost { get; set; } = 0.75f;

        [JsonPropertyName("style")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? Style { get; set; } = 0.0f;

        [JsonPropertyName("use_speaker_boost")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? SpeakerBoost { get; set; } = true;

        [JsonPropertyName("speed")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? Speed { get; set; } = 1f;

        [JsonPropertyName("clone_strength")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? CloneStrength { get; set; }
    }
}
