// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.TextToSpeech
{
    /// <summary>
    /// Audio effects applied to generated speech: a filter preset, perceived distance, a reverb
    /// environment, a background noise bed, and stereo panning.
    /// </summary>
    public sealed class AudioEffectsSpec
    {
        public AudioEffectsSpec() { }

        [JsonConstructor]
        public AudioEffectsSpec(
            string filterPresetId = null,
            float? distance = null,
            string environmentId = null,
            string backgroundNoiseId = null,
            float? sendLevel = null,
            float? pan = null)
        {
            FilterPresetId = filterPresetId;
            Distance = distance;
            EnvironmentId = environmentId;
            BackgroundNoiseId = backgroundNoiseId;
            SendLevel = sendLevel;
            Pan = pan;
        }

        /// <summary>
        /// ID of a filter preset that colors the voice, such as <c>phone</c> or <c>old_radio</c>.
        /// </summary>
        [JsonPropertyName("filter_preset_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string FilterPresetId { get; set; }

        /// <summary>
        /// How far the speaker sounds from the microphone, from 0 (close, unchanged) to 1 (far).
        /// </summary>
        [JsonPropertyName("distance")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? Distance { get; set; }

        /// <summary>
        /// ID of a reverb environment that places the voice in a space, such as <c>small_room</c> or <c>hall</c>.
        /// </summary>
        [JsonPropertyName("environment_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string EnvironmentId { get; set; }

        /// <summary>
        /// ID of a background noise bed looped under the voice, such as <c>cafe</c> or <c>keyboard</c>.
        /// </summary>
        [JsonPropertyName("background_noise_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string BackgroundNoiseId { get; set; }

        /// <summary>
        /// How much of the voice feeds the reverb, from 0 (none) to 1 (full).
        /// Only applies when <see cref="EnvironmentId"/> is set; 0 turns the reverb off.
        /// </summary>
        [JsonPropertyName("send_level")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? SendLevel { get; set; }

        /// <summary>
        /// Stereo position of the voice, from -1 (hard left) through 0 (center) to 1 (hard right).
        /// </summary>
        [JsonPropertyName("pan")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public float? Pan { get; set; }
    }
}
