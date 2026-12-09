// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.Voices;
using System;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToDialogue
{
    /// <summary>
    /// A single speaker turn in a multi-voice Text-to-Dialogue request.
    /// </summary>
    public sealed class DialogueInput
    {
        public DialogueInput(string text, string voiceId)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (string.IsNullOrWhiteSpace(voiceId))
            {
                throw new ArgumentNullException(nameof(voiceId));
            }

            Text = text;
            VoiceId = voiceId;
        }

        public DialogueInput(string text, Voice voice)
            : this(text, voice?.Id ?? throw new ArgumentNullException(nameof(voice)))
        {
        }

        [JsonPropertyName("text")]
        public string Text { get; }

        [JsonPropertyName("voice_id")]
        public string VoiceId { get; }
    }

    /// <summary>
    /// Optional generation settings for Text-to-Dialogue synthesis.
    /// </summary>
    public sealed class DialogueSettings
    {
        public DialogueSettings(double? stability = null, double? similarity = null, double? cloneStrength = null)
        {
            Stability = stability;
            Similarity = similarity;
            CloneStrength = cloneStrength;
        }

        [JsonPropertyName("stability")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Stability { get; }

        [JsonPropertyName("similarity")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? Similarity { get; }

        [JsonPropertyName("clone_strength")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public double? CloneStrength { get; }
    }

    /// <summary>
    /// Timing and character index metadata for a speaker segment in a synthesized dialogue.
    /// </summary>
    public sealed class VoiceSegment
    {
        [JsonInclude]
        [JsonPropertyName("voice_id")]
        public string VoiceId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("start_time_seconds")]
        public double StartTimeSeconds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("end_time_seconds")]
        public double EndTimeSeconds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_start_index")]
        public int CharacterStartIndex { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_end_index")]
        public int CharacterEndIndex { get; private set; }

        [JsonInclude]
        [JsonPropertyName("dialogue_input_index")]
        public int DialogueInputIndex { get; private set; }
    }
}
