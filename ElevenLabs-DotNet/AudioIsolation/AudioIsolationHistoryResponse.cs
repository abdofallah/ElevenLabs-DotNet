// Licensed under the MIT License. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ElevenLabs.AudioIsolation
{
    public sealed class AudioIsolationHistoryItem
    {
        [JsonInclude]
        [JsonPropertyName("id")]
        public string Id { get; private set; }

        [JsonInclude]
        [JsonPropertyName("title")]
        public string Title { get; private set; }

        [JsonInclude]
        [JsonPropertyName("created_at_unix")]
        public long CreatedAtUnix { get; private set; }

        [JsonIgnore]
        public DateTime CreatedAt
            => DateTimeOffset.FromUnixTimeSeconds(CreatedAtUnix).DateTime;

        [JsonInclude]
        [JsonPropertyName("format")]
        public string Format { get; private set; }

        [JsonInclude]
        [JsonPropertyName("duration_seconds")]
        public double? DurationSeconds { get; private set; }

        [JsonInclude]
        [JsonPropertyName("download_url")]
        public string DownloadUrl { get; private set; }

        [JsonInclude]
        [JsonPropertyName("icon_url")]
        public string IconUrl { get; private set; }

        [JsonInclude]
        [JsonPropertyName("source_video_url")]
        public string SourceVideoUrl { get; private set; }

        [JsonInclude]
        [JsonPropertyName("supports_video")]
        public bool SupportsVideo { get; private set; }

        [JsonInclude]
        [JsonPropertyName("processing")]
        public bool Processing { get; private set; }

        [JsonInclude]
        [JsonPropertyName("video_processing_failed")]
        public bool VideoProcessingFailed { get; private set; }

        [JsonInclude]
        [JsonPropertyName("preview_b64")]
        public string PreviewBase64 { get; private set; }
    }

    public sealed class AudioIsolationHistoryResponse
    {
        [JsonInclude]
        [JsonPropertyName("items")]
        public IReadOnlyList<AudioIsolationHistoryItem> Items { get; private set; }

        [JsonInclude]
        [JsonPropertyName("has_more")]
        public bool HasMore { get; private set; }
    }
}
