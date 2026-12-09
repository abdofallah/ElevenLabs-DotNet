// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Paginated list of language targets for a dubbing project.
    /// </summary>
    public sealed class DubbingLanguageListResponse
    {
        /// <summary>
        /// The page of language targets.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("languages")]
        public IReadOnlyList<DubbingLanguageResponse> Languages { get; private set; }

        /// <summary>
        /// Opaque cursor to pass as <c>cursor</c> for the next page, or null when there are no more results.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("next_cursor")]
        public string NextCursor { get; private set; }
    }
}
