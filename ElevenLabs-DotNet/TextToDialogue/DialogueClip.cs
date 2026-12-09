// Licensed under the MIT License. See LICENSE in the project root for license information.

using ElevenLabs.TextToSpeech;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.TextToDialogue
{
    /// <summary>
    /// Generated multi-speaker dialogue audio clip with optional character timestamps and voice segments.
    /// </summary>
    public sealed class DialogueClip : GeneratedClip
    {
        internal DialogueClip(string id, string text, ReadOnlyMemory<byte> clipData, int sampleRate = 44100)
            : base(id, text, clipData, sampleRate)
        {
        }

        public TimestampedTranscriptCharacter[] TimestampedTranscriptCharacters { get; internal init; }

        public TimestampedTranscriptCharacter[] NormalizedTimestampedTranscriptCharacters { get; internal init; }

        public IReadOnlyList<VoiceSegment> VoiceSegments { get; internal init; }
    }

    internal sealed class DialogueTimestampResponse
    {
        [JsonInclude]
        [JsonPropertyName("audio_base64")]
        public string AudioBase64 { get; private set; }

        [JsonIgnore]
        public ReadOnlyMemory<byte> AudioBytes
            => string.IsNullOrEmpty(AudioBase64)
                ? ReadOnlyMemory<byte>.Empty
                : Convert.FromBase64String(AudioBase64);

        [JsonInclude]
        [JsonPropertyName("alignment")]
        public Alignment Alignment { get; private set; }

        [JsonInclude]
        [JsonPropertyName("normalized_alignment")]
        public Alignment NormalizedAlignment { get; private set; }

        [JsonInclude]
        [JsonPropertyName("voice_segments")]
        public VoiceSegment[] VoiceSegments { get; private set; }
    }
}
