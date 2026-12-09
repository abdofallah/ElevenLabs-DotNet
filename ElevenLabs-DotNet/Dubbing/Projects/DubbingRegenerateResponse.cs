// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Response returned when triggering regeneration of a dubbing language target.
    /// </summary>
    public sealed class DubbingRegenerateResponse
    {
        /// <summary>
        /// The segment IDs re-synthesized by this regeneration.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("regenerated_segment_ids")]
        public IReadOnlyList<string> RegeneratedSegmentIds { get; private set; }

        /// <summary>
        /// Seconds of audio covered by this regeneration.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("regenerated_seconds")]
        public double RegeneratedSeconds { get; private set; }

        /// <summary>
        /// Seconds billed after applying the free-regeneration allowance.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("charged_seconds")]
        public double ChargedSeconds { get; private set; }

        /// <summary>
        /// Remaining free-regeneration seconds for this language target after this regeneration.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("free_regeneration_seconds_remaining")]
        public double FreeRegenerationSecondsRemaining { get; private set; }
    }
}
