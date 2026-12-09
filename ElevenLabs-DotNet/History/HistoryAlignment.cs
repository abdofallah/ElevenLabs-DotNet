// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.History
{
    public sealed class HistoryAlignment
    {
        [JsonInclude]
        [JsonPropertyName("characters")]
        public IReadOnlyList<string> Characters { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_start_times_seconds")]
        public IReadOnlyList<double> CharacterStartTimesSeconds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("character_end_times_seconds")]
        public IReadOnlyList<double> CharacterEndTimesSeconds { get; private set; }
    }
}
