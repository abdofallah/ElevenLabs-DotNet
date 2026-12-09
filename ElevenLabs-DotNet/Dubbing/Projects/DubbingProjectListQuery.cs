// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;

namespace ElevenLabs.Dubbing
{
    /// <summary>
    /// Query parameters for listing dubbing projects via <c>GET /v1/dubbing/project</c>.
    /// </summary>
    public sealed record DubbingProjectListQuery
    {
        public DubbingProjectListQuery(
            string cursor = null,
            int? pageSize = null,
            DubbingProjectStatus? status = null,
            DubbingSortDirection? sortDirection = null)
        {
            Cursor = cursor;
            PageSize = pageSize;
            Status = status;
            SortDirection = sortDirection;
        }

        /// <summary>
        /// Opaque cursor from a previous response's <c>next_cursor</c>.
        /// </summary>
        [JsonPropertyName("cursor")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public string Cursor { get; init; }

        /// <summary>
        /// Number of projects per page (clamped to 1..100, default 20).
        /// </summary>
        [JsonPropertyName("page_size")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? PageSize { get; init; }

        /// <summary>
        /// Optional status filter.
        /// </summary>
        [JsonPropertyName("status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DubbingProjectStatus? Status { get; init; }

        /// <summary>
        /// Optional creation-time sort direction (<c>ASCENDING</c> or <c>DESCENDING</c>).
        /// </summary>
        [JsonPropertyName("sort_direction")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DubbingSortDirection? SortDirection { get; init; }

        public DubbingProjectListQuery WithCursor(string cursor) => this with { Cursor = cursor };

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
                    DubbingProjectStatus.Queued => "queued",
                    DubbingProjectStatus.Preparing => "preparing",
                    DubbingProjectStatus.Processing => "processing",
                    DubbingProjectStatus.Ready => "ready",
                    DubbingProjectStatus.Failed => "failed",
                    _ => Status.Value.ToString().ToLowerInvariant()
                };
            }

            if (SortDirection.HasValue)
            {
                parameters["sort_direction"] = SortDirection.Value switch
                {
                    DubbingSortDirection.Ascending => "ASCENDING",
                    DubbingSortDirection.Descending => "DESCENDING",
                    _ => SortDirection.Value.ToString().ToUpperInvariant()
                };
            }

            return parameters;
        }
    }
}
