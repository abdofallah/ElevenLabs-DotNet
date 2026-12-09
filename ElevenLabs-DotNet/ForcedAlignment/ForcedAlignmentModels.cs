// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace ElevenLabs.ForcedAlignment
{
    public sealed class ForcedAlignmentRequest
    {
        public ForcedAlignmentRequest(Stream file, string text, string fileName = "audio.mp3")
        {
            File = file;
            Text = text;
            FileName = fileName;
        }

        public Stream File { get; set; }

        public string Text { get; set; }

        public string FileName { get; set; }
    }

    public sealed class ForcedAlignmentResponse
    {
        [JsonPropertyName("characters")]
        public IReadOnlyList<ForcedAlignmentCharacter> Characters { get; set; }

        [JsonPropertyName("words")]
        public IReadOnlyList<ForcedAlignmentWord> Words { get; set; }

        [JsonPropertyName("loss")]
        public double Loss { get; set; }
    }

    public sealed class ForcedAlignmentCharacter
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("start")]
        public double Start { get; set; }

        [JsonPropertyName("end")]
        public double End { get; set; }
    }

    public sealed class ForcedAlignmentWord
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("start")]
        public double Start { get; set; }

        [JsonPropertyName("end")]
        public double End { get; set; }

        [JsonPropertyName("loss")]
        public double Loss { get; set; }
    }
}
