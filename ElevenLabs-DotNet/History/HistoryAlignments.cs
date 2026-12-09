// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace ElevenLabs.History
{
    public sealed class HistoryAlignments
    {
        [JsonInclude]
        [JsonPropertyName("alignment")]
        public HistoryAlignment Alignment { get; private set; }

        [JsonInclude]
        [JsonPropertyName("normalized_alignment")]
        public HistoryAlignment NormalizedAlignment { get; private set; }
    }
}
