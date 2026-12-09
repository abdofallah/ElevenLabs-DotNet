// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Query parameters for listing language targets via <c>GET /v1/dubbing/project/{project_id}/language</c>.
    /// </summary>
    public sealed record DubbingLanguageListQuery
    {
        public DubbingLanguageListQuery(
            string cursor = null,
            int? pageSize = null,
            DubbingLanguageStatus? status = null)
        {
            Cursor = cursor;
            PageSize = pageSize;
            Status = status;
        }

        /// <summary>
        /// Opaque cursor from a previous response's <c>next_cursor</c>.
        /// </summary>
        [JsonPropertyName("cursor")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public string Cursor { get; init; }

        /// <summary>
        /// Number of language targets per page (clamped to 1..100, default 20).
        /// </summary>
        [JsonPropertyName("page_size")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? PageSize { get; init; }

        /// <summary>
        /// Optional status filter.
        /// </summary>
        [JsonPropertyName("status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DubbingLanguageStatus? Status { get; init; }

        public DubbingLanguageListQuery WithCursor(string cursor) => this with { Cursor = cursor };

        internal Dictionary<string, string> ToQueryParameters()
        {
            var parameters = new Dictionary<string, string>();

            if (!string.IsNullOrWhiteSpace(Cursor))
            {
                parameters["cursor"] = Uri.EscapeDataString(Cursor);
            }

            if (PageSize.HasValue)
            {
                parameters["page_size"] = PageSize.Value.ToString(CultureInfo.InvariantCulture);
            }

            if (Status.HasValue)
            {
                parameters["status"] = Status.Value switch
                {
                    DubbingLanguageStatus.Queued => "queued",
                    DubbingLanguageStatus.Processing => "processing",
                    DubbingLanguageStatus.Completed => "completed",
                    DubbingLanguageStatus.Stale => "stale",
                    DubbingLanguageStatus.Failed => "failed",
                    _ => Status.Value.ToString().ToLowerInvariant()
                };
            }

            return parameters;
        }
    }
}
