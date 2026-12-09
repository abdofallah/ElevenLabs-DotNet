// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Voices
{
    public sealed class SpeakerSeparation
    {
        [JsonInclude]
        [JsonPropertyName("voice_id")]
        public string VoiceId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("sample_id")]
        public string SampleId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("status")]
        public string Status { get; private set; }

        [JsonInclude]
        [JsonPropertyName("speakers")]
        public IReadOnlyDictionary<string, Speaker> Speakers { get; private set; }

        [JsonInclude]
        [JsonPropertyName("selected_speaker_ids")]
        public IReadOnlyList<string> SelectedSpeakerIds { get; private set; }
    }

    public sealed class Speaker
    {
        [JsonInclude]
        [JsonPropertyName("speaker_id")]
        public string SpeakerId { get; private set; }

        [JsonInclude]
        [JsonPropertyName("duration_secs")]
        public float DurationSecs { get; private set; }

        [JsonInclude]
        [JsonPropertyName("utterances")]
        public IReadOnlyList<Utterance> Utterances { get; private set; }
    }

    public sealed class Utterance
    {
        [JsonInclude]
        [JsonPropertyName("start")]
        public float Start { get; private set; }

        [JsonInclude]
        [JsonPropertyName("end")]
        public float End { get; private set; }
    }
}
